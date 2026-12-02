using System.Globalization;
using System.Net;
using System.Text;
using AccessoriesStore.Models;

namespace AccessoriesStore.Data.Services.Implementations
{
    // Builds the status emails: confirmed, shipped, delivered and cancelled.
    // Same dark and gold design as OrderEmailBuilder (plain HTML with inline styles).
    public static class OrderStatusEmailBuilder
    {
        private const string Gold = "#C9A66B";
        private const string Muted = "#B4AFA7";
        private const string Line = "#2a2a2a";

        // true when this status has its own email
        public static bool HasEmail(OrderStatus status)
        {
            if (status == OrderStatus.Confirmed)
            {
                return true;
            }

            if (status == OrderStatus.Shipped)
            {
                return true;
            }

            if (status == OrderStatus.Delivered)
            {
                return true;
            }

            if (status == OrderStatus.Cancelled)
            {
                return true;
            }

            return false;
        }

        public static string GetSubject(Order order)
        {
            string name = Brand.Name;

            if (order.Status == OrderStatus.Confirmed)
            {
                return "Your order #" + order.Id + " is confirmed · " + name;
            }

            if (order.Status == OrderStatus.Shipped)
            {
                return "Your order #" + order.Id + " is on its way · " + name;
            }

            if (order.Status == OrderStatus.Delivered)
            {
                return "Your order #" + order.Id + " was delivered · " + name;
            }

            if (order.Status == OrderStatus.Cancelled)
            {
                return "Your order #" + order.Id + " was cancelled · " + name;
            }

            return "Update on your order #" + order.Id + " · " + name;
        }

        public static string Build(Order order)
        {
            bool paid = order.PaymentStatus == PaymentStatus.Paid;
            bool hasAccount = !string.IsNullOrWhiteSpace(order.UserId);
            string firstName = GetFirstName(order.ReceiverName);

            // ---------- the words and the progress for each status ----------
            string eyebrow = "Order update";
            string heading = "Hello, " + firstName + ".";
            string message = "There is news about your order.";
            int filled = 0;
            bool showDelivery = false;

            if (order.Status == OrderStatus.Confirmed)
            {
                eyebrow = "Order confirmed";
                heading = "Good news, " + firstName + ".";
                message = "Your order is confirmed and we are preparing your pieces. We will email you again when it is on its way.";
                filled = 2;
                showDelivery = true;
            }
            else if (order.Status == OrderStatus.Shipped)
            {
                eyebrow = "On its way";
                heading = "Your order is on its way, " + firstName + ".";
                message = "Your order has left us and the courier is on the way to you. Please keep your phone close so the courier can reach you.";
                filled = 3;
                showDelivery = true;
            }
            else if (order.Status == OrderStatus.Delivered)
            {
                eyebrow = "Delivered";
                heading = "Your order was delivered.";
                message = "We hope you love your pieces. Thank you for choosing " + Brand.Name + ".";
                filled = 4;
            }
            else if (order.Status == OrderStatus.Cancelled)
            {
                eyebrow = "Order cancelled";
                heading = "Your order was cancelled.";
                message = "Your order was cancelled. If you did not expect this, or you have a question, just reply to this email or message us on WhatsApp.";
            }

            // only a logged-in customer can open My Orders
            if (hasAccount && (order.Status == OrderStatus.Confirmed || order.Status == OrderStatus.Shipped))
            {
                message = message + " You can also follow it in My Orders on our website.";
            }

            if (hasAccount && order.Status == OrderStatus.Delivered)
            {
                message = message + " You can write a review for your pieces in My Orders.";
            }

            var sb = new StringBuilder();

            // ---------- page and card ----------
            sb.AppendLine("<!DOCTYPE html>");
            sb.AppendLine("<html lang=\"en\"><head><meta charset=\"utf-8\" /><meta name=\"viewport\" content=\"width=device-width, initial-scale=1\" /></head>");
            sb.AppendLine("<body style=\"margin:0;padding:0;background:#0A0A0A;\">");
            sb.AppendLine("<table role=\"presentation\" width=\"100%\" cellpadding=\"0\" cellspacing=\"0\" style=\"background:#0A0A0A;\"><tr><td align=\"center\" style=\"padding:32px 12px;\">");
            sb.AppendLine("<table role=\"presentation\" width=\"600\" cellpadding=\"0\" cellspacing=\"0\" style=\"width:100%;max-width:600px;background:#141414;border:1px solid " + Line + ";font-family:Arial,Helvetica,sans-serif;color:#F2EEE8;\">");

            // ---------- brand name ----------
            sb.AppendLine("<tr><td align=\"center\" style=\"padding:36px 24px 8px 24px;\">");
            sb.AppendLine("<span style=\"font-family:Georgia,'Times New Roman',serif;font-size:28px;letter-spacing:8px;text-transform:uppercase;color:#F2EEE8;\">" + Encode(Brand.Name) + "</span>");
            sb.AppendLine("</td></tr>");

            // ---------- title and message ----------
            sb.AppendLine("<tr><td align=\"center\" style=\"padding:24px 32px 8px 32px;\">");
            sb.AppendLine("<p style=\"margin:0 0 8px 0;font-size:12px;letter-spacing:3px;text-transform:uppercase;color:" + Gold + ";\">" + Encode(eyebrow) + "</p>");
            sb.AppendLine("<h1 style=\"margin:0 0 12px 0;font-family:Georgia,'Times New Roman',serif;font-size:30px;font-weight:normal;color:#F2EEE8;\">" + Encode(heading) + "</h1>");
            sb.AppendLine("<p style=\"margin:0;font-size:15px;line-height:1.7;color:" + Muted + ";\">" + Encode(message) + "</p>");
            sb.AppendLine("</td></tr>");

            // ---------- order number ----------
            sb.AppendLine("<tr><td align=\"center\" style=\"padding:20px 32px 8px 32px;\">");
            sb.AppendLine("<table role=\"presentation\" cellpadding=\"0\" cellspacing=\"0\" style=\"border:1px solid " + Gold + ";\"><tr><td style=\"padding:12px 24px;font-size:13px;letter-spacing:2px;text-transform:uppercase;color:" + Gold + ";\">");
            sb.AppendLine("Order #" + order.Id + " &middot; " + order.OrderDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
            sb.AppendLine("</td></tr></table>");
            sb.AppendLine("</td></tr>");

            // ---------- the 4 steps (not for a cancelled order) ----------
            if (filled > 0)
            {
                string[] labels = new string[] { "Placed", "Confirmed", "Shipped", "Delivered" };

                sb.AppendLine("<tr><td style=\"padding:24px 32px 0 32px;\">");
                sb.AppendLine("<table role=\"presentation\" width=\"100%\" cellpadding=\"0\" cellspacing=\"4\"><tr>");

                for (int i = 0; i < labels.Length; i++)
                {
                    string barColor = Line;
                    string textColor = "#7a766f";

                    if (i < filled)
                    {
                        barColor = Gold;
                        textColor = "#F2EEE8";
                    }

                    sb.AppendLine("<td align=\"center\" width=\"25%\" style=\"border-top:3px solid " + barColor + ";padding-top:8px;font-size:11px;letter-spacing:1px;text-transform:uppercase;color:" + textColor + ";\">" + labels[i] + "</td>");
                }

                sb.AppendLine("</tr></table>");
                sb.AppendLine("</td></tr>");
            }

            // ---------- delivery details (confirmed and shipped) ----------
            if (showDelivery)
            {
                string totalLabel = "Total to pay on delivery";

                if (paid)
                {
                    totalLabel = "Total paid";
                }

                sb.AppendLine("<tr><td style=\"padding:28px 32px 0 32px;\">");
                sb.AppendLine("<p style=\"margin:0 0 8px 0;font-size:12px;letter-spacing:3px;text-transform:uppercase;color:" + Gold + ";\">Delivery</p>");
                sb.AppendLine("<p style=\"margin:0;font-size:14px;line-height:1.7;color:#F2EEE8;\">");
                sb.AppendLine(Encode(order.ReceiverName) + "<br />" + Encode(order.AddressLine) + "<br />" + Encode(order.City) + ", " + Encode(order.Governorate) + "<br />" + Encode(order.Phone));
                sb.AppendLine("</p>");
                sb.AppendLine("<p style=\"margin:14px 0 0 0;font-size:14px;color:" + Muted + ";\">" + totalLabel + ": <span style=\"color:#F2EEE8;\">" + Egp(order.Total) + "</span></p>");
                sb.AppendLine("</td></tr>");
            }

            // ---------- footer ----------
            sb.AppendLine("<tr><td align=\"center\" style=\"padding:36px 32px 36px 32px;\">");
            sb.AppendLine("<p style=\"margin:0 0 8px 0;font-size:13px;line-height:1.7;color:" + Muted + ";\">Questions about your order? Just reply to this email");

            if (!string.IsNullOrWhiteSpace(Brand.WhatsApp))
            {
                sb.AppendLine(" or message us on WhatsApp at " + Encode(Brand.WhatsApp));
            }

            sb.AppendLine(" and mention order #" + order.Id + ".</p>");
            sb.AppendLine("<p style=\"margin:0;font-size:12px;color:#7a766f;\">&copy; " + DateTime.UtcNow.Year + " " + Encode(Brand.Name) + "</p>");
            sb.AppendLine("</td></tr>");

            sb.AppendLine("</table>");
            sb.AppendLine("</td></tr></table>");
            sb.AppendLine("</body></html>");

            return sb.ToString();
        }

        // ---------- small helpers ----------

        private static string GetFirstName(string? fullName)
        {
            if (string.IsNullOrWhiteSpace(fullName))
            {
                return "there";
            }

            var parts = fullName.Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries);

            if (parts.Length == 0)
            {
                return "there";
            }

            return parts[0];
        }

        private static string Egp(decimal value)
        {
            return value.ToString("#,##0.##", CultureInfo.InvariantCulture) + " EGP";
        }

        private static string Encode(string? text)
        {
            return WebUtility.HtmlEncode(text ?? "");
        }
    }
}