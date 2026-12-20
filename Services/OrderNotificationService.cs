using Microsoft.AspNetCore.Identity.UI.Services;
using NorthwindWeb.Models;

namespace NorthwindWeb.Services;

public interface IOrderNotificationService
{
    Task<bool> NotifyOrderCreatedAsync(Order order);
}

public sealed class OrderNotificationService : IOrderNotificationService
{
    private readonly IEmailSender _emailSender;
    private readonly IEmailTemplateRenderer _renderer;
    private readonly IConfiguration _config;
    private readonly ILogger<OrderNotificationService> _logger;

    public OrderNotificationService(
        IEmailSender emailSender,
        IEmailTemplateRenderer renderer,
        IConfiguration config,
        ILogger<OrderNotificationService> logger)
    {
        _emailSender = emailSender;
        _renderer = renderer;
        _config = config;
        _logger = logger;
    }

    public async Task<bool> NotifyOrderCreatedAsync(Order order)
    {
        try
        {
            // El modelo Northwind no tiene correo: se usa el destinatario de pruebas.
            var recipient = _config["Notifications:TestRecipient"]
                ?? throw new InvalidOperationException(
                    "Falta Notifications:TestRecipient");

            var values = new Dictionary<string, string?>
            {
                ["Titulo"] = $"Nuevo pedido #{order.OrderId} registrado",
                ["Mensaje"] = "Se ha registrado un nuevo pedido en Northwind con los siguientes datos:",
                ["OrderId"] = order.OrderId.ToString(),
                ["OrderDate"] = order.OrderDate?.ToString("dd/MM/yyyy") ?? "—",
                ["Cliente"] = order.CustomerId ?? "—",
                ["ShipTo"] = string.Join(", ", new[]
                    { order.ShipName, order.ShipAddress, order.ShipCity, order.ShipCountry }
                    .Where(s => !string.IsNullOrWhiteSpace(s))),
                ["Freight"] = order.Freight?.ToString("C2") ?? "—",
                ["FechaGeneracion"] = DateTime.Now.ToString("dd/MM/yyyy HH:mm")
            };

            var html = await _renderer.RenderAsync("PedidoNuevo.html", values);

            await _emailSender.SendEmailAsync(
                recipient, $"Northwind - Pedido #{order.OrderId}", html);

            _logger.LogInformation(
                "Notificación enviada para el pedido {OrderId}", order.OrderId);
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex,
                "El pedido {OrderId} se guardó, pero la notificación falló",
                order.OrderId);
            return false;
        }
    }
}