(function () {
    'use strict';

    // 1. Mobile Menu Toggle
    var menuToggle = document.querySelector('[data-menu-toggle]');
    var menuClose = document.querySelector('[data-menu-close]');
    var mobileMenu = document.getElementById('mobileMenu');

    function openMenu() {
        if (!mobileMenu) return;
        mobileMenu.classList.add('is-open');
        mobileMenu.setAttribute('aria-hidden', 'false');
        if (menuToggle) menuToggle.setAttribute('aria-expanded', 'true');
        document.body.classList.add('menu-open');
    }

    function closeMenu() {
        if (!mobileMenu) return;
        mobileMenu.classList.remove('is-open');
        mobileMenu.setAttribute('aria-hidden', 'true');
        if (menuToggle) menuToggle.setAttribute('aria-expanded', 'false');
        document.body.classList.remove('menu-open');
    }

    if (menuToggle) menuToggle.addEventListener('click', openMenu);
    if (menuClose) menuClose.addEventListener('click', closeMenu);

    // 2. Scroll Header state
    var siteHeader = document.getElementById('siteHeader');
    function handleScroll() {
        if (!siteHeader) return;
        if (window.scrollY > 40) {
            siteHeader.classList.add('is-scrolled');
        } else {
            siteHeader.classList.remove('is-scrolled');
        }
    }
    window.addEventListener('scroll', handleScroll, { passive: true });
    handleScroll();

    // 3. Reveal on scroll animations
    var revealElements = document.querySelectorAll('[data-reveal]');
    if ('IntersectionObserver' in window && revealElements.length > 0) {
        var observer = new IntersectionObserver(function (entries) {
            entries.forEach(function (entry) {
                if (entry.isIntersecting) {
                    entry.target.classList.add('is-visible');
                    observer.unobserve(entry.target);
                }
            });
        }, { threshold: 0.1 });

        revealElements.forEach(function (el) { observer.observe(el); });
    } else {
        revealElements.forEach(function (el) { el.classList.add('is-visible'); });
    }

    // 4. Product Gallery Thumbnail Swap
    var mainPhoto = document.getElementById('mainPhoto');
    var thumbs = document.querySelectorAll('[data-thumb]');

    thumbs.forEach(function (btn) {
        btn.addEventListener('click', function () {
            thumbs.forEach(function (t) {
                t.classList.remove('is-active');
                t.setAttribute('aria-pressed', 'false');
            });
            btn.classList.add('is-active');
            btn.setAttribute('aria-pressed', 'true');

            var img = btn.querySelector('img');
            if (img && mainPhoto) {
                mainPhoto.classList.add('is-swapping');
                setTimeout(function () {
                    mainPhoto.src = img.src;
                    mainPhoto.classList.remove('is-swapping');
                }, 120);
            }
        });
    });

    // 5. Lightbox for Zoom
    var zoomButtons = document.querySelectorAll('[data-lightbox]');
    var lightbox = document.createElement('div');
    lightbox.className = 'lightbox';
    lightbox.innerHTML = '<button type="button" class="icon-btn lightbox__close" aria-label="Close lightbox"><svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.4"><path d="M6 6l12 12M18 6L6 18"/></svg></button><img src="" alt="" />';
    document.body.appendChild(lightbox);

    var lbImg = lightbox.querySelector('img');
    var lbClose = lightbox.querySelector('.lightbox__close');

    function openLightbox(src) {
        if (!lbImg) return;
        lbImg.src = src;
        lightbox.classList.add('is-open');
        document.body.style.overflow = 'hidden';
    }

    function closeLightbox() {
        lightbox.classList.remove('is-open');
        document.body.style.overflow = '';
    }

    zoomButtons.forEach(function (btn) {
        btn.addEventListener('click', function () {
            var img = btn.tagName === 'IMG' ? btn : btn.querySelector('img');
            if (img) openLightbox(img.src);
        });
    });

    if (lbClose) lbClose.addEventListener('click', closeLightbox);
    lightbox.addEventListener('click', function (e) {
        if (e.target === lightbox) closeLightbox();
    });

    // 6. Stepper (+ / - quantity)
    document.querySelectorAll('.stepper').forEach(function (stepper) {
        var input = stepper.querySelector('input[type="number"]');
        var btns = stepper.querySelectorAll('button[data-step]');

        btns.forEach(function (b) {
            b.addEventListener('click', function () {
                if (!input) return;
                var step = parseInt(b.getAttribute('data-step') || '0', 10);
                var val = parseInt(input.value || '1', 10);
                var min = parseInt(input.min || '1', 10);
                var newVal = val + step;
                if (newVal >= min) {
                    input.value = newVal;
                    input.dispatchEvent(new Event('change', { bubbles: true }));
                }
            });
        });
    });

    // 7. Interactive Star Picker for Reviews
    var starPicker = document.querySelector('[data-star-picker]');
    var ratingSelect = document.getElementById('rating');

    if (starPicker && ratingSelect) {
        starPicker.innerHTML = '';
        for (var i = 1; i <= 5; i++) {
            var starBtn = document.createElement('button');
            starBtn.type = 'button';
            starBtn.setAttribute('data-val', i);
            starBtn.innerHTML = '<svg viewBox="0 0 24 24" fill="currentColor"><path d="M12 2.5l2.9 6.3 6.9.7-5.2 4.7 1.5 6.8L12 17.5 5.9 21l1.5-6.8L2.2 9.5l6.9-.7z"/></svg>';
            starPicker.appendChild(starBtn);
        }

        function updateStars(val) {
            starPicker.querySelectorAll('button').forEach(function (b, idx) {
                b.classList.toggle('is-on', idx < val);
            });
        }

        starPicker.querySelectorAll('button').forEach(function (b) {
            b.addEventListener('click', function () {
                var v = parseInt(b.getAttribute('data-val'), 10);
                ratingSelect.value = v;
                updateStars(v);
            });
        });

        updateStars(parseInt(ratingSelect.value || '5', 10));
    }

    // 8. Light / dark theme toggle
    var themeButtons = document.querySelectorAll('[data-theme-toggle]');
    var themeMeta = document.querySelector('meta[name="theme-color"]');

    function currentTheme() {
        return document.documentElement.getAttribute('data-theme') === 'light' ? 'light' : 'dark';
    }

    function applyTheme(theme) {
        document.documentElement.setAttribute('data-theme', theme);

        if (themeMeta) {
            themeMeta.setAttribute('content', theme === 'light' ? '#FAF8F4' : '#0A0A0A');
        }

        var label = theme === 'light' ? 'Switch to dark mode' : 'Switch to light mode';
        themeButtons.forEach(function (b) {
            b.setAttribute('aria-label', label);
            b.setAttribute('title', label);
        });
    }

    applyTheme(currentTheme());

    themeButtons.forEach(function (b) {
        b.addEventListener('click', function () {
            var next = currentTheme() === 'light' ? 'dark' : 'light';
            applyTheme(next);

            try { localStorage.setItem('theme', next); } catch (e) { }
        });
    });
})();
/* SIDE MENU EXTRA: close on outside click and Esc.
   TO UNDO: delete this whole block. */
(function () {
    'use strict';

    var sideMenu = document.getElementById('mobileMenu');
    var sideToggle = document.querySelector('[data-menu-toggle]');

    if (!sideMenu) return;

    function closeSideMenu() {
        sideMenu.classList.remove('is-open');
        sideMenu.setAttribute('aria-hidden', 'true');
        if (sideToggle) sideToggle.setAttribute('aria-expanded', 'false');
        document.body.classList.remove('menu-open');
    }

    // click on the dark area outside the panel
    sideMenu.addEventListener('click', function (e) {
        if (e.target === sideMenu) {
            closeSideMenu();
        }
    });

    // Esc key
    document.addEventListener('keydown', function (e) {
        if (e.key === 'Escape' && sideMenu.classList.contains('is-open')) {
            closeSideMenu();
        }
    });
})();
/* CART SUGGESTIONS ARROWS: scroll the row left and right.
   TO UNDO: delete this whole block. */
(function () {
    'use strict';

    document.addEventListener('click', function (e) {
        var button = e.target.closest('[data-suggest-prev], [data-suggest-next]');

        if (!button) {
            return;
        }

        var section = button.closest('.cart-suggest');
        var rail = section ? section.querySelector('[data-suggest-rail]') : null;

        if (!rail) {
            return;
        }

        var direction = button.hasAttribute('data-suggest-next') ? 1 : -1;

        rail.scrollBy({ left: direction * rail.clientWidth * 0.8, behavior: 'smooth' });
    });
})();
/* LIVE SEARCH v2: results while typing, for the side menu box and the Shop page box.
   TO UNDO: delete this whole block. */
(function () {
    'use strict';

    var inputs = document.querySelectorAll('[data-live-search]');

    if (inputs.length === 0) {
        return;
    }

    // each search box has its own results box
    function findBox(input) {
        var inside = input.parentElement ? input.parentElement.querySelector('[data-live-results]') : null;

        if (inside) {
            return inside;
        }

        var next = input.form ? input.form.nextElementSibling : null;

        if (next && next.hasAttribute('data-live-results')) {
            return next;
        }

        return null;
    }

    function setup(input) {
        var box = findBox(input);

        if (!box) {
            return;
        }

        var suggestUrl = input.getAttribute('data-suggest-url');
        var timer = null;
        var requestNumber = 0;

        function clearResults() {
            box.innerHTML = '';
            box.hidden = true;
        }

        function addMessage(text) {
            var message = document.createElement('p');
            message.className = 'live-results__empty';
            message.textContent = text;
            box.appendChild(message);
        }

        function showResults(items, term) {
            box.innerHTML = '';
            box.hidden = false;

            if (items.length === 0) {
                addMessage('No products found for "' + term + '".');
                return;
            }

            items.forEach(function (item) {
                var link = document.createElement('a');
                link.className = 'live-item';
                link.href = item.url;

                if (item.image) {
                    var image = document.createElement('img');
                    image.src = item.image;
                    image.alt = '';
                    image.width = 56;
                    image.height = 70;
                    link.appendChild(image);
                }

                var text = document.createElement('span');
                text.className = 'live-item__text';

                var name = document.createElement('span');
                name.className = 'live-item__name';
                name.textContent = item.name;
                text.appendChild(name);

                var price = document.createElement('span');
                price.className = 'live-item__price';

                if (item.soldOut) {
                    price.textContent = item.price + ' · Sold out';
                } else {
                    price.textContent = item.price;
                }

                text.appendChild(price);
                link.appendChild(text);
                box.appendChild(link);
            });

            var all = document.createElement('a');
            all.className = 'live-results__all';
            all.href = input.form.action + '?search=' + encodeURIComponent(term);
            all.textContent = 'See all results';
            box.appendChild(all);
        }

        function search(term) {
            requestNumber = requestNumber + 1;
            var thisRequest = requestNumber;

            fetch(suggestUrl + '?term=' + encodeURIComponent(term), {
                credentials: 'same-origin',
                headers: { 'X-Requested-With': 'XMLHttpRequest' }
            })
                .then(function (response) {
                    return response.json();
                })
                .then(function (items) {
                    // a newer search was started: ignore this old answer
                    if (thisRequest !== requestNumber) {
                        return;
                    }

                    showResults(items, term);
                })
                .catch(function () {
                    if (thisRequest === requestNumber) {
                        clearResults();
                    }
                });
        }

        input.addEventListener('input', function () {
            var term = input.value.trim();

            window.clearTimeout(timer);

            if (term.length < 2) {
                requestNumber = requestNumber + 1;
                clearResults();
                return;
            }

            timer = window.setTimeout(function () {
                search(term);
            }, 250);
        });

        // the dropdown on the Shop page: show it again when the box is clicked, hide it with Esc
        if (box.classList.contains('live-results--floating')) {
            input.addEventListener('focus', function () {
                if (box.children.length > 0) {
                    box.hidden = false;
                }
            });

            input.addEventListener('keydown', function (event) {
                if (event.key === 'Escape') {
                    box.hidden = true;
                }
            });
        }
    }

    inputs.forEach(setup);

    // click outside the Shop page box: close its dropdown
    document.addEventListener('click', function (event) {
        document.querySelectorAll('.live-results--floating').forEach(function (box) {
            if (box.parentElement && !box.parentElement.contains(event.target)) {
                box.hidden = true;
            }
        });
    });

    // the search icon in the header opens the side menu and puts the cursor in its box
    var menuInput = document.querySelector('#mobileMenu [data-live-search]');
    var headerSearch = document.querySelector('.site-header__search');
    var menuToggle = document.querySelector('[data-menu-toggle]');

    if (menuInput && headerSearch && menuToggle) {
        headerSearch.addEventListener('click', function (event) {
            event.preventDefault();
            menuToggle.click();

            window.setTimeout(function () {
                menuInput.focus();
            }, 200);
        });
    }
})();