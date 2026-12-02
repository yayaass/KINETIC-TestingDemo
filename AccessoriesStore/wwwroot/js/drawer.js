/* =====================================================================
   drawer.js
   Opens the Cart and the Wishlist in a slide-in side panel instead of
   going to a separate page.

   What it does:
   1) A click on any link to /Cart or /Wishlist opens the panel.
   2) The page is fetched in the background and only its main content is
      placed inside the panel.
   3) Forms inside the panel (remove, heart, quantity) are sent in the
      background and the panel refreshes, so nothing reloads.
   4) The + and - buttons in the panel work by themselves and the quantity
      saves automatically half a second after the last change.
   5) "Add to cart" on a product page is sent in the background, then the
      panel opens with the cart. If the server refuses (for example not
      enough stock) the message is shown under the button.
   6) The cart count bubble in the header is updated every time.

   Put this file in wwwroot/js/drawer.js
   To undo it, remove the <script> line for it in _Layout.cshtml.
   ===================================================================== */
(function () {
    "use strict";

    var drawer = document.getElementById("sideDrawer");

    if (!drawer) {
        return;
    }

    var panel = drawer.querySelector(".drawer__panel");
    var titleElement = document.getElementById("drawerTitle");
    var bodyElement = document.getElementById("drawerBody");

    var currentUrl = "";
    var lastTrigger = null;
    var heartsDirty = false;

    // ---------- which kind of page is this link? (cart / wishlist / neither) ----------
    function getKind(url) {
        var path = new URL(url, window.location.href).pathname;
        var match = path.match(/(?:^|\/)(cart|wishlist)(?:\/index)?\/?$/i);

        if (match) {
            return match[1].toLowerCase();
        }

        return null;
    }

    function getCartUrl() {
        var cartLink = document.querySelector("a.cart-link");

        if (cartLink && cartLink.href) {
            return cartLink.href;
        }

        return new URL("/Cart", window.location.origin).href;
    }

    // ---------- the cart count bubble in the header ----------
    function getBadgeCount(freshDocument) {
        var freshBadge = freshDocument.querySelector(".cart-link__badge");

        if (!freshBadge || freshBadge.classList.contains("is-zero")) {
            return 0;
        }

        var number = parseInt(freshBadge.textContent, 10);

        if (isNaN(number)) {
            return 0;
        }

        return number;
    }

    function syncBadge(freshDocument) {
        var freshBadge = freshDocument.querySelector(".cart-link__badge");

        if (!freshBadge) {
            return;
        }

        var badges = document.querySelectorAll(".cart-link__badge");

        badges.forEach(function (badge) {
            badge.textContent = freshBadge.textContent;
            badge.classList.toggle("is-zero", freshBadge.classList.contains("is-zero"));
        });
    }

    function updateTitle(freshDocument) {
        var kind = getKind(currentUrl);

        if (kind === "wishlist") {
            titleElement.textContent = "Wishlist";
            return;
        }

        var count = getBadgeCount(freshDocument);

        if (count > 0) {
            titleElement.textContent = "Your cart (" + count + ")";
        } else {
            titleElement.textContent = "Your cart";
        }
    }

    // ---------- show a short message inside the panel ----------
    function showMessage(text, fullPageUrl) {
        bodyElement.innerHTML = "";

        var paragraph = document.createElement("p");
        paragraph.className = "drawer__state";
        paragraph.textContent = text;

        if (fullPageUrl) {
            paragraph.appendChild(document.createTextNode(" "));

            var link = document.createElement("a");
            link.className = "ul ul--gold";
            link.href = fullPageUrl;
            link.setAttribute("data-drawer-fullpage", "");
            link.textContent = "Open the full page";
            paragraph.appendChild(link);
        }

        bodyElement.appendChild(paragraph);
    }

    // ---------- put the main content of a fetched page inside the panel ----------
    function renderDocument(html) {
        var freshDocument = new DOMParser().parseFromString(html, "text/html");
        var main = freshDocument.getElementById("main-content");

        if (!main) {
            throw new Error("No main content found");
        }

        var savedScroll = bodyElement.scrollTop;

        bodyElement.innerHTML = main.innerHTML;
        bodyElement.scrollTop = savedScroll;

        syncBadge(freshDocument);
        updateTitle(freshDocument);
    }

    // ---------- load the page and show it ----------
    function loadContent(url, silent) {
        if (!silent) {
            showMessage("Loading…", null);
        }

        return fetch(url, {
            credentials: "same-origin",
            headers: { "X-Requested-With": "XMLHttpRequest" }
        })
            .then(function (response) {
                var finalPath = new URL(response.url, window.location.href).pathname;

                // not logged in: the server sent us to the login page, so go there normally
                if (/\/account\//i.test(finalPath)) {
                    window.location.href = url;
                    return null;
                }

                return response.text();
            })
            .then(function (html) {
                if (html === null) {
                    return;
                }

                renderDocument(html);
            })
            .catch(function () {
                showMessage("We could not load this right now.", url);
            });
    }

    // ---------- open and close ----------
    function openDrawer(url, trigger) {
        currentUrl = url;
        lastTrigger = trigger || document.activeElement;

        if (getKind(url) === "wishlist") {
            titleElement.textContent = "Wishlist";
        } else {
            titleElement.textContent = "Your cart";
        }

        // if the phone menu is open, close it first
        var mobileMenu = document.getElementById("mobileMenu");
        var menuCloseButton = document.querySelector("[data-menu-close]");

        if (mobileMenu && mobileMenu.classList.contains("is-open") && menuCloseButton) {
            menuCloseButton.click();
        }

        drawer.classList.add("is-open");
        drawer.setAttribute("aria-hidden", "false");
        document.body.classList.add("drawer-open");

        panel.focus();
        loadContent(url, false);
    }

    function closeDrawer() {
        drawer.classList.remove("is-open");
        drawer.setAttribute("aria-hidden", "true");
        document.body.classList.remove("drawer-open");

        if (heartsDirty) {
            heartsDirty = false;
            refreshHearts();
        }

        if (lastTrigger && typeof lastTrigger.focus === "function") {
            lastTrigger.focus();
        }
    }

    // ---------- clicks ----------
    document.addEventListener("click", function (event) {
        if (event.defaultPrevented || event.button !== 0) {
            return;
        }

        if (event.metaKey || event.ctrlKey || event.shiftKey || event.altKey) {
            return;
        }

        // close buttons and the dark backdrop
        var closeButton = event.target.closest("[data-drawer-close]");

        if (closeButton) {
            event.preventDefault();
            closeDrawer();
            return;
        }

        var link = event.target.closest("a[href]");

        if (!link) {
            return;
        }

        // links inside the panel
        if (drawer.contains(link)) {
            if (link.hasAttribute("data-drawer-fullpage")) {
                return;
            }

            // a link to the page we are already on: just close the panel
            var targetWithoutHash = link.href.split("#")[0];
            var currentWithoutHash = window.location.href.split("#")[0];

            if (targetWithoutHash === currentWithoutHash) {
                event.preventDefault();
            }

            closeDrawer();
            return;
        }

        if (link.target === "_blank" || link.hasAttribute("data-no-drawer")) {
            return;
        }

        var kind = getKind(link.href);

        if (!kind) {
            return;
        }

        // already on that page: let the link work normally
        if (getKind(window.location.href) === kind) {
            return;
        }

        event.preventDefault();
        openDrawer(link.href, link);
    });

    // ---------- the + and - buttons inside the panel ----------
    // This runs first (capture) and stops the click here, so it works even if
    // site.js only knows about the buttons that were on the page at the start.
    function scheduleQuantityUpdate(form) {
        if (!form) {
            return;
        }

        window.clearTimeout(form.drawerTimer);

        form.drawerTimer = window.setTimeout(function () {
            if (!form.isConnected) {
                return;
            }

            if (typeof form.requestSubmit === "function") {
                form.requestSubmit();
            } else {
                form.dispatchEvent(new Event("submit", { bubbles: true, cancelable: true }));
            }
        }, 500);
    }

    bodyElement.addEventListener("click", function (event) {
        var stepButton = event.target.closest("[data-step]");

        if (!stepButton) {
            return;
        }

        event.preventDefault();
        event.stopPropagation();

        var stepper = stepButton.closest(".stepper");

        if (!stepper) {
            return;
        }

        var input = stepper.querySelector('input[type="number"]');

        if (!input) {
            return;
        }

        var step = parseInt(stepButton.getAttribute("data-step"), 10) || 0;
        var minimum = input.min !== "" ? parseInt(input.min, 10) : 0;
        var value = parseInt(input.value, 10);

        if (isNaN(value)) {
            value = minimum;
        }

        input.value = Math.max(minimum, value + step);

        scheduleQuantityUpdate(input.form);
    }, true);

    // typing a number by hand also saves
    bodyElement.addEventListener("change", function (event) {
        var input = event.target;

        if (input && input.matches && input.matches('input[type="number"][name="quantity"]')) {
            scheduleQuantityUpdate(input.form);
        }
    });

    // ---------- forms inside the panel (quantity, remove, heart) ----------
    bodyElement.addEventListener("submit", function (event) {
        var form = event.target;
        var method = (form.getAttribute("method") || "get").toUpperCase();

        if (method !== "POST") {
            return;
        }

        var action = new URL(form.getAttribute("action") || window.location.href, window.location.href);

        // going to checkout: leave the panel and open the page normally
        if (/\/checkout/i.test(action.pathname)) {
            return;
        }

        event.preventDefault();

        var data;

        try {
            data = new FormData(form, event.submitter);
        } catch (error) {
            data = new FormData(form);
        }

        if (form.classList.contains("wish-form")) {
            heartsDirty = true;
        }

        form.classList.add("is-busy");

        fetch(action.href, {
            method: "POST",
            body: data,
            credentials: "same-origin",
            headers: { "X-Requested-With": "XMLHttpRequest" }
        })
            .then(function (response) {
                // the server sent us back to the same page (cart or wishlist):
                // use that answer directly, so messages like "not enough stock" are shown
                var finalKind = getKind(response.url);

                if (finalKind && finalKind === getKind(currentUrl)) {
                    return response.text().then(function (html) {
                        renderDocument(html);
                    });
                }

                return loadContent(currentUrl, true);
            })
            .catch(function () {
                return loadContent(currentUrl, true);
            });
    });

    // ---------- "Add to cart" on a product page: add in the background, then open the panel ----------
    function getSubmitButtons(form) {
        var buttons = Array.prototype.slice.call(
            form.querySelectorAll('button[type="submit"], input[type="submit"]')
        );

        if (form.id) {
            var outside = document.querySelectorAll('[form="' + form.id + '"]');

            outside.forEach(function (button) {
                buttons.push(button);
            });
        }

        return buttons;
    }

    function setButtonsDisabled(buttons, disabled) {
        buttons.forEach(function (button) {
            button.disabled = disabled;
        });
    }

    function removeAddError(form) {
        var old = form.querySelector("[data-add-error]");

        if (old) {
            old.remove();
        }
    }

    function showAddError(form, text) {
        removeAddError(form);

        var notice = document.createElement("div");
        notice.className = "notice notice--error";
        notice.setAttribute("role", "alert");
        notice.setAttribute("data-add-error", "");

        var span = document.createElement("span");
        span.textContent = text;

        notice.appendChild(span);
        form.insertBefore(notice, form.firstChild);
    }

    function addToCart(form, action, submitter) {
        var buttons = getSubmitButtons(form);
        var data;

        try {
            data = new FormData(form, submitter);
        } catch (error) {
            data = new FormData(form);
        }

        removeAddError(form);
        setButtonsDisabled(buttons, true);

        fetch(action.href, {
            method: "POST",
            body: data,
            credentials: "same-origin",
            headers: { "X-Requested-With": "XMLHttpRequest" }
        })
            .then(function (response) {
                if (!response.ok) {
                    throw new Error("Add failed");
                }

                return response.text();
            })
            .then(function (html) {
                var freshDocument = new DOMParser().parseFromString(html, "text/html");
                var errorSpan = freshDocument.querySelector(".notice--error span");

                setButtonsDisabled(buttons, false);

                if (errorSpan && errorSpan.textContent.trim() !== "") {
                    showAddError(form, errorSpan.textContent.trim());
                    return;
                }

                openDrawer(getCartUrl(), submitter || form);
            })
            .catch(function () {
                // something unexpected: do it the normal way
                setButtonsDisabled(buttons, false);
                form.submit();
            });
    }

    document.addEventListener("submit", function (event) {
        var form = event.target;

        if (!(form instanceof HTMLFormElement)) {
            return;
        }

        if (drawer.contains(form)) {
            return;
        }

        var method = (form.getAttribute("method") || "get").toUpperCase();

        if (method !== "POST") {
            return;
        }

        var action = new URL(form.getAttribute("action") || window.location.href, window.location.href);

        if (!/(?:^|\/)cart\/add\/?$/i.test(action.pathname)) {
            return;
        }

        event.preventDefault();
        addToCart(form, action, event.submitter);
    });

    // ---------- hearts: read the real state from the server, so the next click does the right thing ----------
    // A heart form is recognised by its hidden fields (like the product id) and by any number in its action.
    function getHeartKey(form) {
        var parts = [];
        var hiddenInputs = form.querySelectorAll('input[type="hidden"]');

        hiddenInputs.forEach(function (input) {
            if (input.name !== "__RequestVerificationToken") {
                parts.push(input.name + "=" + input.value);
            }
        });

        var actionNumbers = (form.getAttribute("action") || "").match(/\d+/g) || [];

        return parts.join("&") + "|" + actionNumbers.join(",");
    }

    // Fetches the current page again and swaps every heart (outside the panel) for the fresh one.
    // Returns how many hearts were replaced. It never fails: on any problem it returns 0.
    function refreshHearts() {
        return fetch(window.location.href, {
            credentials: "same-origin",
            cache: "no-store",
            headers: { "X-Requested-With": "XMLHttpRequest" }
        })
            .then(function (response) {
                return response.text();
            })
            .then(function (html) {
                var freshDocument = new DOMParser().parseFromString(html, "text/html");
                var freshForms = Array.prototype.slice.call(freshDocument.querySelectorAll("form.wish-form"));
                var liveForms = Array.prototype.slice.call(document.querySelectorAll("form.wish-form"));
                var replaced = 0;

                liveForms.forEach(function (liveForm) {
                    if (drawer.contains(liveForm)) {
                        return;
                    }

                    var key = getHeartKey(liveForm);

                    if (key === "|") {
                        return;
                    }

                    var match = freshForms.find(function (freshForm) {
                        return getHeartKey(freshForm) === key;
                    });

                    if (match) {
                        liveForm.replaceWith(document.importNode(match, true));
                        replaced = replaced + 1;
                    }
                });

                return replaced;
            })
            .catch(function () {
                return 0;
            });
    }

    // ---------- the heart on product cards: saved in the background, the page does not reload ----------
    document.addEventListener("submit", function (event) {
        var form = event.target;

        if (!(form instanceof HTMLFormElement)) {
            return;
        }

        if (!form.classList.contains("wish-form")) {
            return;
        }

        // hearts inside the side panel are handled by the panel itself
        if (drawer.contains(form)) {
            return;
        }

        var method = (form.getAttribute("method") || "get").toUpperCase();

        if (method !== "POST") {
            return;
        }

        event.preventDefault();

        var button = form.querySelector('button[type="submit"]');
        var action = new URL(form.getAttribute("action") || window.location.href, window.location.href);

        if (button) {
            button.disabled = true;
        }

        fetch(action.href, {
            method: "POST",
            body: new FormData(form),
            credentials: "same-origin",
            headers: { "X-Requested-With": "XMLHttpRequest" }
        })
            .then(function (response) {
                var finalPath = new URL(response.url, window.location.href).pathname;

                // not logged in: go to the login page normally
                if (/\/account\//i.test(finalPath)) {
                    window.location.href = response.url;
                    return;
                }

                if (!response.ok) {
                    throw new Error("Heart failed");
                }

                // on the full wishlist page the card must disappear, so reload that one page
                if (getKind(window.location.href) === "wishlist") {
                    window.location.reload();
                    return;
                }

                // read the real state back from the server and swap the heart for the fresh one
                return refreshHearts().then(function (replaced) {
                    if (replaced === 0 && form.isConnected) {
                        form.classList.toggle("is-active");
                    }

                    if (button && form.isConnected) {
                        button.disabled = false;
                    }
                });
            })
            .catch(function () {
                // something unexpected: do it the normal way
                if (button) {
                    button.disabled = false;
                }

                form.submit();
            });
    });

    // ---------- keyboard: Esc closes, Tab stays inside the panel ----------
    document.addEventListener("keydown", function (event) {
        if (!drawer.classList.contains("is-open")) {
            return;
        }

        if (event.key === "Escape") {
            closeDrawer();
            return;
        }

        if (event.key !== "Tab") {
            return;
        }

        var focusable = panel.querySelectorAll(
            'a[href], button:not([disabled]), input:not([disabled]):not([type="hidden"]), select:not([disabled]), textarea:not([disabled]), [tabindex]:not([tabindex="-1"])'
        );

        if (focusable.length === 0) {
            return;
        }

        var first = focusable[0];
        var last = focusable[focusable.length - 1];

        if (event.shiftKey && (document.activeElement === first || document.activeElement === panel)) {
            event.preventDefault();
            last.focus();
        } else if (!event.shiftKey && document.activeElement === last) {
            event.preventDefault();
            first.focus();
        }
    });
})();
