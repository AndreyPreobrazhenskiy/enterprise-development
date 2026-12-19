using System.Net.Http.Json;
using FoodDelivery.Application.Contracts.DTOs;
using FoodDelivery.Web.Client.Models;

namespace FoodDelivery.Web.Client.Services;

/// <summary>
/// Обеспечивает взаимодействие клиентского приложения
/// с API сервиса доставки еды
/// </summary>
/// <param name="httpClient">
/// HTTP-клиент для выполнения запросов к серверу
/// </param>
public sealed class OrdersApi(HttpClient httpClient)
{
    /// <summary>
    /// Получает заказы и связанные справочники
    /// для отображения в пользовательском интерфейсе
    /// </summary>
    /// <param name="onlyNotDelivered">
    /// Признак получения только недоставленных заказов
    /// </param>
    /// <param name="cancellationToken">
    /// Токен отмены операции
    /// </param>
    /// <returns>
    /// Данные страницы заказов
    /// </returns>
    public async Task<OrdersData> GetOrdersDataAsync(
        bool onlyNotDelivered,
        CancellationToken cancellationToken = default)
    {
        var ordersUrl = onlyNotDelivered
            ? "api/orders/not-delivered"
            : "api/orders";

        var ordersTask = GetListAsync<OrderDto>(
            ordersUrl,
            cancellationToken);

        var customersTask = GetListAsync<CustomerDto>(
            "api/customers",
            cancellationToken);

        var restaurantsTask = GetListAsync<RestaurantDto>(
            "api/restaurants",
            cancellationToken);

        var dishesTask = GetListAsync<DishDto>(
            "api/dishes",
            cancellationToken);

        await Task.WhenAll(
            ordersTask,
            customersTask,
            restaurantsTask,
            dishesTask);

        var orders = await ordersTask;
        var customers = await customersTask;
        var restaurants = await restaurantsTask;
        var dishes = await dishesTask;

        return new OrdersData(
            orders.OrderByDescending(order => order.Id).ToList(),

            customers.ToDictionary(
                customer => customer.Id,
                customer => $"{customer.LastName} {customer.FirstName}"),

            restaurants.ToDictionary(
                restaurant => restaurant.Id,
                restaurant => restaurant.Name),

            dishes.ToDictionary(
                dish => dish.Id,
                dish => dish.Name));
    }

    /// <summary>
    /// Отмечает выбранный заказ доставленным
    /// </summary>
    /// <param name="orderId">
    /// Идентификатор заказа
    /// </param>
    /// <param name="cancellationToken">
    /// Токен отмены операции
    /// </param>
    /// <returns>
    /// Обновлённый заказ
    /// </returns>
    public async Task<OrderDto> MarkAsDeliveredAsync(
        int orderId,
        CancellationToken cancellationToken = default)
    {
        var order = await httpClient.GetFromJsonAsync<OrderDto>(
            $"api/orders/{orderId}",
            cancellationToken)
            ?? throw new InvalidOperationException(
                "Не удалось получить заказ");

        if (order.DeliveredAt is not null)
        {
            return order;
        }

        var deliveredAt = DateTime.SpecifyKind(
            DateTime.Now,
            DateTimeKind.Unspecified);

        if (deliveredAt <= order.CreatedAt)
        {
            throw new InvalidOperationException(
                "Дата доставки должна быть позже даты создания заказа");
        }

        var dto = new OrderCreateUpdateDto(
            order.CustomerId,
            order.RestaurantId,
            order.CreatedAt,
            deliveredAt);

        using var response = await httpClient.PutAsJsonAsync(
            $"api/orders/{orderId}",
            dto,
            cancellationToken);

        response.EnsureSuccessStatusCode();

        return await response.Content.ReadFromJsonAsync<OrderDto>(
            cancellationToken: cancellationToken)
            ?? throw new InvalidOperationException(
                "Сервер не вернул обновлённый заказ");
    }

    /// <summary>
    /// Получает список объектов указанного типа
    /// по относительному адресу API
    /// </summary>
    /// <typeparam name="T">
    /// Тип получаемых объектов
    /// </typeparam>
    /// <param name="url">
    /// Относительный адрес ресурса
    /// </param>
    /// <param name="cancellationToken">
    /// Токен отмены операции
    /// </param>
    /// <returns>
    /// Список полученных объектов
    /// </returns>
    private async Task<List<T>> GetListAsync<T>(
        string url,
        CancellationToken cancellationToken)
    {
        return await httpClient.GetFromJsonAsync<List<T>>(
            url,
            cancellationToken)
            ?? throw new InvalidOperationException(
                $"Сервер не вернул данные по адресу {url}");
    }
}