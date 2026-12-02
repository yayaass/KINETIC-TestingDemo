using AccessoriesStore.Data.Services.Implementations;
using AccessoriesStore.Data.Services.Interfaces;
using AccessoriesStore.Models;
using AccessoriesStore.ViewModels.Admin;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AccessoriesStore.Controllers.Admin
{
    [Authorize(Roles = "Admin")]
    public class AdminOrderController : Controller
    {
        private readonly IOrderService _orderService;
        private readonly IEmailService _emailService;

        public AdminOrderController(IOrderService orderService, IEmailService emailService)
        {
            _orderService = orderService;
            _emailService = emailService;
        }

        public async Task<IActionResult> Index(OrderStatus? status)
        {
            var orders = await _orderService.GetAllAsync(status);

            ViewBag.SelectedStatus = status;
            return View(orders);
        }

        public async Task<IActionResult> Details(int id)
        {
            var order = await _orderService.GetByIdAsync(id);

            if (order == null)
            {
                return NotFound();
            }

            var viewModel = new AdminOrderDetailsViewModel();
            viewModel.Order = order;
            viewModel.NextStatuses = _orderService.GetNextStatuses(order.Status);

            return View(viewModel);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ChangeStatus(int id, OrderStatus newStatus)
        {
            var error = await _orderService.ChangeStatusAsync(id, newStatus);

            if (error != null)
            {
                TempData["Error"] = error;
            }
            else
            {
                TempData["Success"] = "Order #" + id + " is now " + newStatus + ".";

                // send the status email in the background, so the admin page does not wait for it
                if (OrderStatusEmailBuilder.HasEmail(newStatus))
                {
                    var order = await _orderService.GetByIdAsync(id);

                    if (order != null && !string.IsNullOrWhiteSpace(order.Email))
                    {
                        string subject = OrderStatusEmailBuilder.GetSubject(order);
                        string html = OrderStatusEmailBuilder.Build(order);
                        string toEmail = order.Email;
                        string toName = order.ReceiverName;

                        _ = Task.Run(() => _emailService.SendAsync(toEmail, toName, subject, html));
                    }
                }
            }

            return RedirectToAction("Details", new { id = id });
        }
    }
}