using AccessoriesStore.Data.Services.Implementations;
using AccessoriesStore.Data.Services.Interfaces;
using AccessoriesStore.Filters;
using AccessoriesStore.Models;
using AccessoriesStore.ViewModels.Checkout;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
namespace AccessoriesStore.Controllers
{
    [AdminCannotShop]
    public class CheckoutController : Controller
    {
        private readonly ICartService _cartService;
        private readonly IOrderService _orderService;
        private readonly IShippingZoneService _shippingZoneService;
       
        private readonly IPaymentService _paymentService;

        private readonly IEmailService _emailService;
        private readonly UserManager<ApplicationUser> _userManager;

        public CheckoutController(
            ICartService cartService,
            IOrderService orderService,
            IShippingZoneService shippingZoneService,
            IPaymentService paymentService,
            UserManager<ApplicationUser> userManager,
            IEmailService emailService)
        {
            _cartService = cartService;
            _orderService = orderService;
            _shippingZoneService = shippingZoneService;
            _paymentService = paymentService;
            _userManager = userManager;
            _emailService = emailService;
        }

        private string? GetUserId()
        {
            return User.FindFirstValue(ClaimTypes.NameIdentifier);
        }

        private string? GetGuestId()
        {
            return Request.Cookies["GuestCartId"];
        }

        // fills the display-only parts of the view model (cart lines, subtotal, governorates)
        private async Task FillDisplayData(CheckoutViewModel model)
        {
            var items = await _cartService.GetCartAsync(GetUserId(), GetGuestId());
            var zones = await _shippingZoneService.GetAllAsync();

            model.Items = items;
            model.Subtotal = items.Sum(i => (i.Product.SalePrice ?? i.Product.Price) * i.Quantity);
            model.ShippingZones = zones.Where(z => z.IsActive).ToList();
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var model = new CheckoutViewModel();
            await FillDisplayData(model);

            if (model.Items.Count == 0)
            {
                return RedirectToAction("Index", "Cart");
            }

            // a logged-in customer gets his name and email prefilled
            var user = await _userManager.GetUserAsync(User);
            if (user != null)
            {
                model.ReceiverName = user.FullName;
                model.Email = user.Email;
            }

            model.PaymentMethod = PaymentMethod.CashOnDelivery;

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Index(CheckoutViewModel model)
        {
            // the card tab only works when it is switched on in Brand.cs
            bool payByCard = Brand.CardPaymentEnabled && model.PaymentMethod == PaymentMethod.OnlinePayment;

            var card = new CardPayment();
            card.CardNumber = model.CardNumber;
            card.CardName = model.CardName;
            card.CardExpiry = model.CardExpiry;
            card.CardCvv = model.CardCvv;

            // 1) check the card fields together with the delivery fields, so the customer sees every error at once
            if (payByCard)
            {
                var cardErrors = _paymentService.ValidateCard(card);

                foreach (var cardError in cardErrors)
                {
                    ModelState.AddModelError(cardError.Key, cardError.Value);
                }
            }

            if (!ModelState.IsValid)
            {
                await FillDisplayData(model);
                return View(model);
            }

            // 2) "charge" the card (TEST MODE: nothing real happens)
            PaymentResult? payment = null;

            if (payByCard)
            {
                payment = await _paymentService.ChargeAsync(card);

                if (!payment.Success)
                {
                    ModelState.AddModelError("", payment.Message ?? "The payment was declined.");
                    await FillDisplayData(model);
                    return View(model);
                }
            }

            // 3) build the order
            var order = new Order();
            order.ReceiverName = model.ReceiverName;
            order.Phone = model.Phone;
            order.Email = model.Email;
            order.Governorate = model.Governorate;
            order.City = model.City;
            order.AddressLine = model.AddressLine;
            order.Notes = model.Notes;

            if (payment != null)
            {
                order.PaymentMethod = PaymentMethod.OnlinePayment;
                order.PaymentStatus = PaymentStatus.Paid;
                order.CardBrand = payment.Brand;
                order.CardLast4 = payment.Last4;
                order.PaymentReference = payment.Reference;
            }
            else
            {
                order.PaymentMethod = PaymentMethod.CashOnDelivery;
                order.PaymentStatus = PaymentStatus.Unpaid;
            }

            var error = await _orderService.PlaceOrderAsync(order, GetUserId(), GetGuestId(), model.CouponCode);

            if (error != null)
            {
                // in test mode no money moved, so the customer can simply try again
                if (payment != null)
                {
                    error = error + " Your card was not charged (test mode).";
                }

                ModelState.AddModelError("", error);
                await FillDisplayData(model);
                return View(model);
            }

            // send the confirmation email in the background, so the customer does not wait for it
            if (!string.IsNullOrWhiteSpace(order.Email))
            {
                var savedOrder = await _orderService.GetByIdAsync(order.Id);

                if (savedOrder != null)
                {
                    string subject = "We received your order #" + savedOrder.Id + " · " + Brand.Name;
                    string html = OrderEmailBuilder.Build(savedOrder);
                    string toEmail = savedOrder.Email;
                    string toName = savedOrder.ReceiverName;

                    _ = Task.Run(() => _emailService.SendAsync(toEmail, toName, subject, html));
                }
            }

            TempData["LastOrderId"] = order.Id;
            return RedirectToAction("Success");
        }

        [HttpGet]
        public async Task<IActionResult> Success()
        {
            // Peek = read it without deleting it, so refreshing the page still works
            var orderId = TempData.Peek("LastOrderId");

            if (orderId == null)
            {
                return RedirectToAction("Index", "Home");
            }

            var order = await _orderService.GetByIdAsync((int)orderId);

            if (order == null)
            {
                return RedirectToAction("Index", "Home");
            }

            return View(order);
        }
    }
}