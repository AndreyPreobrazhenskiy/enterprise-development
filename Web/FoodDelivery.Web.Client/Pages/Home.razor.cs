using System.Net.Http;
using System.Text.Json;
using FoodDelivery.Application.Contracts.DTOs;
using FoodDelivery.Web.Client.Models;
using FoodDelivery.Web.Client.Services;
using Microsoft.AspNetCore.Components;

namespace FoodDelivery.Web.Client.Pages;

/// <summary>
/// Предоставляет логику страницы просмотра и управления заказами
/// </summary>
public partial class Home : IDisposable
{
    /// <summary>
    /// Сервис взаимодействия с API
    /// </summary>
    [Inject]
    private OrdersApi Api { get; set; } = default!;

    private readonly CancellationTokenSource _cancellation = new();

    private OrdersData? _data;

    private string _search = string.Empty;

    private string? _error;

    private string? _message;

    private bool _isLoading;

    private bool _onlyNotDelivered;

    /// <summary>
    /// Получает список заказов с учётом поисковой строки
    /// </summary>
    private List<OrderDto> FilteredOrders
    {
        get
        {
            if (_data is null)
            {
                return [];
            }

            var search = _search.Trim();

            if (string.IsNullOrWhiteSpace(search))
            {
                return _data.Orders;
            }

            return _data.Orders
                .Where(order =>
                    order.Id.ToString().Contains(search) ||
                    GetCustomerName(order.CustomerId)
                        .Contains(
                            search,
                            StringComparison.OrdinalIgnoreCase) ||
                    GetRestaurantName(order.RestaurantId)
                        .Contains(
                            search,
                            StringComparison.OrdinalIgnoreCase))
                .ToList();
        }
    }

    /// <summary>
    /// Загружает данные при инициализации страницы
    /// </summary>
    /// <returns>
    /// Задача инициализации компонента
    /// </returns>
    protected override async Task OnInitializedAsync()
    {
        await LoadAsync();
    }

    /// <summary>
    /// Загружает заказы и связанные справочники с сервера
    /// </summary>
    /// <returns>
    /// Задача загрузки данных
    /// </returns>
    private async Task LoadAsync()
    {
        await ExecuteAsync(async () =>
        {
            _data = null;

            _data = await Api.GetOrdersDataAsync(
                _onlyNotDelivered,
                _cancellation.Token);
        });
    }

    /// <summary>
    /// Отмечает выбранный заказ доставленным
    /// и обновляет данные на странице
    /// </summary>
    /// <param name="order">
    /// Выбранный заказ
    /// </param>
    /// <returns>
    /// Задача обновления заказа
    /// </returns>
    private async Task DeliverAsync(OrderDto order)
    {
        await ExecuteAsync(async () =>
        {
            if (_data is null)
            {
                return;
            }

            var updatedOrder = await Api.MarkAsDeliveredAsync(
                order.Id,
                _cancellation.Token);

            if (_onlyNotDelivered)
            {
                _data.Orders.RemoveAll(
                    item => item.Id == order.Id);
            }
            else
            {
                var index = _data.Orders.FindIndex(
                    item => item.Id == order.Id);

                if (index >= 0)
                {
                    _data.Orders[index] = updatedOrder;
                }
            }

            _message = $"Заказ №{order.Id} доставлен";
        });
    }

    /// <summary>
    /// Выполняет асинхронную операцию
    /// и обрабатывает возможные ошибки
    /// </summary>
    /// <param name="operation">
    /// Выполняемая операция
    /// </param>
    /// <returns>
    /// Задача выполнения операции
    /// </returns>
    private async Task ExecuteAsync(Func<Task> operation)
    {
        if (_isLoading)
        {
            return;
        }

        _isLoading = true;
        _error = null;
        _message = null;

        try
        {
            await operation();
        }
        catch (OperationCanceledException)
            when (_cancellation.IsCancellationRequested)
        {
            // Компонент был закрыт.
        }
        catch (OperationCanceledException)
        {
            _error = "Превышено время ожидания ответа сервера";
        }
        catch (HttpRequestException exception)
        {
            _error = exception.StatusCode is { } status
                ? $"Сервер вернул ошибку HTTP {(int)status}"
                : "Не удалось подключиться к серверу";
        }
        catch (JsonException)
        {
            _error = "Получен некорректный ответ сервера";
        }
        catch (InvalidOperationException exception)
        {
            _error = exception.Message;
        }
        finally
        {
            _isLoading = false;
        }
    }

    /// <summary>
    /// Возвращает имя покупателя по идентификатору
    /// </summary>
    private string GetCustomerName(int id)
    {
        return _data?.Customers.GetValueOrDefault(id)
            ?? $"Покупатель №{id}";
    }

    /// <summary>
    /// Возвращает название ресторана по идентификатору
    /// </summary>
    private string GetRestaurantName(int id)
    {
        return _data?.Restaurants.GetValueOrDefault(id)
            ?? $"Ресторан №{id}";
    }

    /// <summary>
    /// Возвращает название блюда по идентификатору
    /// </summary>
    private string GetDishName(int id)
    {
        return _data?.Dishes.GetValueOrDefault(id)
            ?? $"Блюдо №{id}";
    }

    /// <summary>
    /// Отменяет незавершённые операции
    /// и освобождает используемые ресурсы
    /// </summary>
    public void Dispose()
    {
        _cancellation.Cancel();
        _cancellation.Dispose();
    }
}