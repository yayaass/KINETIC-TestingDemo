using System.Globalization;
using System.Net;
using System.Text;
using AccessoriesStore.Models;

namespace AccessoriesStore.Data.Services.Implementations
{
    // Builds the order confirmation email (plain HTML with inline styles, so every mail app shows it correctly).
    public static class OrderEmailBuilder
    {
        private const string Gold = "#C9A66B";
        private const string Muted = "#B4AFA7";
        private const string Line = "#2a2a2a";

        public static string Build(Order order)
        {
            var items = order.OrderItems ?? new List<OrderItem>();
            bool paid = order.PaymentStatus == PaymentStatus.Paid;

            string firstName = GetFirstName(order.ReceiverName);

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

            // ---------- thank you ----------
            sb.AppendLine("<tr><td align=\"center\" style=\"padding:24px 32px 8px 32px;\">");
            sb.AppendLine("<p style=\"margin:0 0 8px 0;font-size:12px;letter-spacing:3px;text-transform:uppercase;color:" + Gold + ";\">Order received</p>");
            sb.AppendLine("<h1 style=\"margin:0 0 12px 0;font-family:Georgia,'Times New Roman',serif;font-size:30px;font-weight:normal;color:#F2EEE8;\">Thank you, " + Encode(firstName) + ".</h1>");
            string followText;

            if (!string.IsNullOrWhiteSpace(order.UserId))
            {
                followText = "You can follow the progress of your order in My Orders on our website.";
            }
            else
            {
                followText = "We will email you when your order is confirmed, shipped and delivered.";
            }

            if (paid)
            {
                sb.AppendLine("<p style=\"margin:0;font-size:15px;line-height:1.7;color:" + Muted + ";\">We received your order and your payment. We will call you to confirm it, then your pieces are on their way. " + Encode(followText) + "</p>");
            }
            else
            {
                sb.AppendLine("<p style=\"margin:0;font-size:15px;line-height:1.7;color:" + Muted + ";\">We received your order. We will call you to confirm it, then your pieces are on their way. " + Encode(followText) + " You pay in cash when they arrive.</p>");
            }

            sb.AppendLine("</td></tr>");

            // ---------- order number and date ----------
            sb.AppendLine("<tr><td align=\"center\" style=\"padding:20px 32px 8px 32px;\">");
            sb.AppendLine("<table role=\"presentation\" cellpadding=\"0\" cellspacing=\"0\" style=\"border:1px solid " + Gold + ";\"><tr><td style=\"padding:12px 24px;font-size:13px;letter-spacing:2px;text-transform:uppercase;color:" + Gold + ";\">");
            sb.AppendLine("Order #" + order.Id + " &middot; " + order.OrderDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
            sb.AppendLine("</td></tr></table>");
            sb.AppendLine("</td></tr>");

            // ---------- the items ----------
            sb.AppendLine("<tr><td style=\"padding:24px 32px 0 32px;\">");
            sb.AppendLine("<table role=\"presentation\" width=\"100%\" cellpadding=\"0\" cellspacing=\"0\">");

            foreach (var item in items)
            {
                string option = GetOptionLabel(item);
                decimal lineTotal = item.UnitPrice * item.Quantity;

                sb.AppendLine("<tr>");
                sb.Append("<td style=\"padding:14px 0;border-bottom:1px solid " + Line + ";font-size:15px;color:#F2EEE8;\">");
                sb.Append(Encode(item.ProductName));

                if (option != "")
                {
                    sb.Append("<br /><span style=\"font-size:12px;color:" + Muted + ";\">" + Encode(option) + "</span>");
                }

                sb.Append("<br /><span style=\"font-size:12px;color:" + Muted + ";\">Qty " + item.Quantity + " &times; " + Egp(item.UnitPrice) + "</span>");
                sb.AppendLine("</td>");
                sb.AppendLine("<td align=\"right\" style=\"padding:14px 0;border-bottom:1px solid " + Line + ";font-size:15px;color:#F2EEE8;white-space:nowrap;\">" + Egp(lineTotal) + "</td>");
                sb.AppendLine("</tr>");
            }

            sb.AppendLine("</table>");
            sb.AppendLine("</td></tr>");

            // ---------- the totals ----------
            sb.AppendLine("<tr><td style=\"padding:8px 32px 0 32px;\">");
            sb.AppendLine("<table role=\"presentation\" width=\"100%\" cellpadding=\"0\" cellspacing=\"0\">");
            sb.AppendLine(TotalRow("Subtotal", Egp(order.Subtotal), false));
            sb.AppendLine(TotalRow("Shipping", Egp(order.ShippingFee), false));

            if (order.DiscountAmount > 0)
            {
                sb.AppendLine(TotalRow("Discount", "&minus; " + Egp(order.DiscountAmount), false));
            }

            sb.AppendLine(TotalRow(paid ? "Total paid" : "Total to pay on delivery", Egp(order.Total), true));
            sb.AppendLine("</table>");
            sb.AppendLine("</td></tr>");

            // ---------- delivery and payment ----------
            sb.AppendLine("<tr><td style=\"padding:28px 32px 0 32px;\">");
            sb.AppendLine("<p style=\"margin:0 0 8px 0;font-size:12px;letter-spacing:3px;text-transform:uppercase;color:" + Gold + ";\">Delivery</p>");
            sb.AppendLine("<p style=\"margin:0;font-size:14px;line-height:1.7;color:#F2EEE8;\">");
            sb.AppendLine(Encode(order.ReceiverName) + "<br />" + Encode(order.AddressLine) + "<br />" + Encode(order.City) + ", " + Encode(order.Governorate) + "<br />" + Encode(order.Phone));
            sb.AppendLine("</p>");
            sb.AppendLine("</td></tr>");

            sb.AppendLine("<tr><td style=\"padding:20px 32px 0 32px;\">");
            sb.AppendLine("<p style=\"margin:0 0 8px 0;font-size:12px;letter-spacing:3px;text-transform:uppercase;color:" + Gold + ";\">Payment</p>");
            sb.AppendLine("<p style=\"margin:0;font-size:14px;line-height:1.7;color:#F2EEE8;\">" + Encode(GetPaymentText(order, paid)) + "</p>");
            sb.AppendLine("</td></tr>");

            if (!string.IsNullOrWhiteSpace(order.Notes))
            {
                sb.AppendLine("<tr><td style=\"padding:20px 32px 0 32px;\">");
                sb.AppendLine("<p style=\"margin:0 0 8px 0;font-size:12px;letter-spacing:3px;text-transform:uppercase;color:" + Gold + ";\">Your notes</p>");
                sb.AppendLine("<p style=\"margin:0;font-size:14px;line-height:1.7;color:#F2EEE8;\">" + Encode(order.Notes) + "</p>");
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

        private static string TotalRow(string label, string value, bool isLast)
        {
            string size = isLast ? "17px" : "14px";
            string color = isLast ? "#F2EEE8" : Muted;
            string border = isLast ? "border-top:1px solid " + Line + ";" : "";
            string padding = isLast ? "padding:14px 0 0 0;" : "padding:6px 0;";

            var sb = new StringBuilder();
            sb.Append("<tr>");
            sb.Append("<td style=\"" + padding + border + "font-size:" + size + ";color:" + color + ";\">" + label + "</td>");
            sb.Append("<td align=\"right\" style=\"" + padding + border + "font-size:" + size + ";color:" + color + ";white-space:nowrap;\">" + value + "</td>");
            sb.Append("</tr>");

            return sb.ToString();
        }

        private static string GetPaymentText(Order order, bool paid)
        {
            if (paid)
            {
                string last4 = string.IsNullOrEmpty(order.CardLast4) ? "" : " •••• " + order.CardLast4;
                return "Paid by card" + last4 + " (test)";
            }

            return "Cash on delivery. Pay the courier when your order arrives.";
        }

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

        private static string GetOptionLabel(OrderItem item)
        {
            var parts = new List<string>();

            if (!string.IsNullOrWhiteSpace(item.Size))
            {
                parts.Add(item.Size.Trim());
            }

            if (!string.IsNullOrWhiteSpace(item.Color))
            {
                parts.Add(item.Color.Trim());
            }

            return string.Join(" / ", parts);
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
