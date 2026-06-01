using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.SignalR;
using WebApp_SignalR2025.Models;
using System.Collections.Concurrent;

namespace WebApp_SignalR2025.Hubs
{
    [Authorize] 
    public class ChatHub : Hub
    {
        private readonly UserManager<ApplicationUser> _userManager;

        //отслеживание онлайн пользователей где ключ айдишник юзера, а значение множетсво соедининей
        private static readonly ConcurrentDictionary<string, HashSet<string>> _userConnections = new();
        //список групп
        private static readonly List<string> _groupNames = new() { "FIIT", "ServerProg", "Graphics" };
        //хранение истории сообщений где ключ название группы, значение список сообщений
        private static readonly ConcurrentDictionary<string, List<ChatMessage>> _groupMessages = new();

        public ChatHub(UserManager<ApplicationUser> userManager)
        {
            _userManager = userManager;
        }

        public record ChatMessage(string UserId, string DisplayName, string AvatarUrl, string Message, string Timestamp);

        public override async Task OnConnectedAsync()
        {
            var user = await _userManager.GetUserAsync(Context.User!);
            if (user == null) return;

            lock (_userConnections)
            {
                if (!_userConnections.ContainsKey(user.Id))
                    _userConnections[user.Id] = new HashSet<string>();
                _userConnections[user.Id].Add(Context.ConnectionId);
            }

            //по умолчанию все попадают в общую группу
            await Groups.AddToGroupAsync(Context.ConnectionId, "FIIT");
            await BroadcastOnlineCount();

            //отправить новому клиенту актуальный список групп
            await Clients.Caller.SendAsync("GroupListUpdated", _groupNames);

            if (_groupMessages.TryGetValue("FIIT", out var history))
                await Clients.Caller.SendAsync("LoadHistory", history);

            await base.OnConnectedAsync();
        }

        public override async Task OnDisconnectedAsync(Exception? exception)
        {
            var user = await _userManager.GetUserAsync(Context.User!);
            if (user == null) return;

            lock (_userConnections)
            {
                if (_userConnections.TryGetValue(user.Id, out var connections))
                {
                    connections.Remove(Context.ConnectionId);
                    if (connections.Count == 0)
                        _userConnections.TryRemove(user.Id, out _);
                }
            }

            await BroadcastOnlineCount();
            await base.OnDisconnectedAsync(exception);
        }

        public async Task SendMessage(string groupName, string message)
        {
            var user = await _userManager.GetUserAsync(Context.User!);
            if (user == null) return;

            var avatarUrl = user.AvatarUrl ?? $"https://api.dicebear.com/7.x/avataaars/svg?seed={Uri.EscapeDataString(user.DisplayName)}";
            var timestamp = DateTime.Now.ToString("HH:mm");

            var msg = new ChatMessage(user.Id, user.DisplayName, avatarUrl, message, timestamp);

            //сохраняем в историю и рассылаем всем в группе
            _groupMessages.GetOrAdd(groupName, _ => new List<ChatMessage>()).Add(msg);
            await Clients.Group(groupName).SendAsync("ReceiveMessage", user.Id, user.DisplayName, avatarUrl, message, timestamp);
        }

        public async Task TypingNotification(string groupName)
        {
            var user = await _userManager.GetUserAsync(Context.User!);
            if (user == null) return;

            await Clients.OthersInGroup(groupName).SendAsync("UserTyping", user.DisplayName);
        }

        public async Task CreateGroup(string groupName)
        {
            //защита от создания дубликатов и пустых названий
            if (string.IsNullOrWhiteSpace(groupName) || _groupNames.Contains(groupName)) return;
            _groupNames.Add(groupName);
            //обновляем список групп у всех клиентов
            await Clients.All.SendAsync("GroupListUpdated", _groupNames);
        }

        public async Task JoinGroup(string groupName)
        {
            var user = await _userManager.GetUserAsync(Context.User!);
            if (user == null) return;

            await Groups.AddToGroupAsync(Context.ConnectionId, groupName);
            await Clients.Caller.SendAsync("JoinedGroup", groupName);

            //подгружаем историю при входе в группу
            if (_groupMessages.TryGetValue(groupName, out var history))
                await Clients.Caller.SendAsync("LoadHistory", history);
            else
                await Clients.Caller.SendAsync("LoadHistory", new List<ChatMessage>());
        }

        public async Task LeaveGroup(string groupName)
        {
            await Groups.RemoveFromGroupAsync(Context.ConnectionId, groupName);
            await Clients.Caller.SendAsync("LeftGroup", groupName);
        }

        private async Task BroadcastOnlineCount()
        {
            int count;
            lock (_userConnections)
            {
                count = _userConnections.Count;
            }
            //рассылаем всем актуальное число онлайн-пользователей
            await Clients.All.SendAsync("OnlineCountUpdated", count);
        }
    }
}