using Avalonia.Controls;
using Avalonia.Interactivity;
using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Text;
using System.Threading.Tasks;

namespace NetworkAnalyzer;

public partial class MainWindow : Window
{
    
    private ObservableCollection<string> _urlHistory = new ObservableCollection<string>();

    public MainWindow()
    {
        InitializeComponent();
        HistoryCombo.ItemsSource = _urlHistory;
        LoadNetworkInterfaces();
    }

    
    private void LoadNetworkInterfaces()
    {
        var interfaces = NetworkInterface.GetAllNetworkInterfaces();
        InterfacesList.ItemsSource = interfaces;
    }

    
    private void OnInterfaceSelected(object? sender, SelectionChangedEventArgs e)
    {
        if (InterfacesList.SelectedItem is NetworkInterface netInterface)
        {
            var sb = new StringBuilder();
            sb.AppendLine("=== ИНФОРМАЦИЯ ОБ ИНТЕРФЕЙСЕ ===");
            sb.AppendLine($"Имя: {netInterface.Name}");
            sb.AppendLine($"Тип интерфейса: {netInterface.NetworkInterfaceType}");
            sb.AppendLine($"Состояние: {netInterface.OperationalStatus}");
            
            // На macOS скорость иногда может отдаваться как -1, поэтому делаем проверку
            long speedMbps = netInterface.Speed / 1_000_000;
            sb.AppendLine($"Скорость соединения: {(speedMbps > 0 ? speedMbps + " Мбит/с" : "Неизвестно")}");
            
            // MAC-адрес
            var macBytes = netInterface.GetPhysicalAddress().GetAddressBytes();
            string macAddress = string.Join(":", macBytes.Select(b => b.ToString("X2")));
            sb.AppendLine($"MAC-адрес: {(string.IsNullOrEmpty(macAddress) ? "Отсутствует" : macAddress)}");

            // IP-адрес и Маска (ищем IPv4)
            var props = netInterface.GetIPProperties();
            var ipv4Info = props.UnicastAddresses.FirstOrDefault(a => a.Address.AddressFamily == AddressFamily.InterNetwork);
            
            if (ipv4Info != null)
            {
                sb.AppendLine($"IP-адрес: {ipv4Info.Address}");
                sb.AppendLine($"Маска подсети: {ipv4Info.IPv4Mask}");
            }
            else
            {
                sb.AppendLine("IP-адрес: IPv4 не назначен");
            }

            InterfaceDetails.Text = sb.ToString();
        }
    }

    // Анализ URL, Ping и DNS
    private async void OnAnalyzeUrlClick(object? sender, RoutedEventArgs e)
    {
        var inputUrl = UrlTextBox.Text?.Trim();
        if (string.IsNullOrWhiteSpace(inputUrl)) return;

        
        if (!inputUrl.StartsWith("http://") && !inputUrl.StartsWith("https://"))
        {
            inputUrl = "https://" + inputUrl;
            UrlTextBox.Text = inputUrl;
        }

        
        if (!_urlHistory.Contains(inputUrl))
        {
            _urlHistory.Add(inputUrl);
            HistoryCombo.SelectedIndex = _urlHistory.Count - 1; // Выбираем последний добавленный элемент
        }

        UrlDetails.Text = "Выполняется анализ и Ping... Пожалуйста, подождите.";

        var sb = new StringBuilder();

        try
        {
            // 1. Парсинг компонентов URI
            Uri uri = new Uri(inputUrl);
            sb.AppendLine("=== КОМПОНЕНТЫ URL ===");
            sb.AppendLine($"Схема (протокол): {uri.Scheme}");
            sb.AppendLine($"Хост: {uri.Host}");
            sb.AppendLine($"Порт: {uri.Port}");
            sb.AppendLine($"Путь: {uri.AbsolutePath}");
            sb.AppendLine($"Параметры запроса: {(string.IsNullOrEmpty(uri.Query) ? "Нет" : uri.Query)}");
            sb.AppendLine($"Фрагмент: {(string.IsNullOrEmpty(uri.Fragment) ? "Нет" : uri.Fragment)}");

            sb.AppendLine("\n=== ТИП АДРЕСА ===");
            sb.AppendLine($"Loopback (внутренний): {(uri.IsLoopback ? "Да" : "Нет")}");

            // 2. Проверка доступности (Ping)
            sb.AppendLine("\n=== ПРОВЕРКА ДОСТУПНОСТИ (PING) ===");
            try
            {
                using Ping ping = new Ping();
                PingReply reply = await ping.SendPingAsync(uri.Host, 3000); // Таймаут 3 секунды
                if (reply.Status == IPStatus.Success)
                {
                    sb.AppendLine($"Статус: Доступен (Успех)");
                    sb.AppendLine($"Время ответа: {reply.RoundtripTime} мс");
                }
                else
                {
                    sb.AppendLine($"Статус: Ошибка ({reply.Status})");
                }
            }
            catch (Exception)
            {
                sb.AppendLine("Статус: Ошибка выполнения Ping (возможно, хост блокирует ICMP пакеты).");
            }

            
            sb.AppendLine("\n=== DNS ИНФОРМАЦИЯ ===");
            try
            {
                var hostEntry = await Dns.GetHostEntryAsync(uri.Host);
                sb.AppendLine($"Официальное имя хоста: {hostEntry.HostName}");
                sb.AppendLine("Связанные IP-адреса:");
                foreach (var ip in hostEntry.AddressList)
                {
                    sb.AppendLine($"- {ip} ({ip.AddressFamily})");
                }
            }
            catch (Exception)
            {
                sb.AppendLine("Ошибка DNS: Не удалось разрешить имя хоста.");
            }
        }
        catch (UriFormatException)
        {
            sb.AppendLine("ОШИБКА: Введен некорректный формат URL.");
        }

        UrlDetails.Text = sb.ToString();
    }

   
    private void OnHistorySelected(object? sender, SelectionChangedEventArgs e)
    {
        if (HistoryCombo.SelectedItem is string selectedUrl)
        {
            UrlTextBox.Text = selectedUrl;
        }
    }
}