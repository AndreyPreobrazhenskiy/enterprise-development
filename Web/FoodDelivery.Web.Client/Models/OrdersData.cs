using FoodDelivery.Application.Contracts.DTOs;

namespace FoodDelivery.Web.Client.Models;

/// <summary>
/// Содержит данные для отображения страницы заказов
/// </summary>
/// <param name="Orders">
/// Список заказов
/// </param>
/// <param name="Customers">
/// Справочник покупателей по идентификаторам
/// </param>
/// <param name="Restaurants">
/// Справочник ресторанов по идентификаторам
/// </param>
/// <param name="Dishes">
/// Справочник блюд по идентификаторам
/// </param>
public sealed record OrdersData(
    List<OrderDto> Orders,
    Dictionary<int, string> Customers,
    Dictionary<int, string> Restaurants,
    Dictionary<int, string> Dishes);