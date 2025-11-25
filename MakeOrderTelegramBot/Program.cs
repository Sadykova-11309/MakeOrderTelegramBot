using System.Text;
using Telegram.Bot;
using Telegram.Bot.Exceptions;
using Telegram.Bot.Polling;
using Telegram.Bot.Types;
using Telegram.Bot.Types.Enums;
using Telegram.Bot.Types.ReplyMarkups;
using static Telegram.Bot.TelegramBotClient;

namespace MakeOrderTelegramBot
{
	internal class Program
	{
		private static readonly Dictionary<long, UserOrder> ActiveOrders = new();
		private static readonly List<MenuItem> Menu = new()
		{
			new MenuItem("ХотДог", 300),
			new MenuItem("Пицца", 500),
			new MenuItem("Сет Суши", 800),
			new MenuItem("Паста Карбонара", 650),
			new MenuItem("Поке", 550),
			new MenuItem("Торт Шоколадный", 340),
			new MenuItem("Pepsi 0.5л", 100),
			new MenuItem("Fanta 0.5л", 110),
			new MenuItem("Яблочный сок 0.3л", 150),
			new MenuItem("Апельсиновый сок 0.3л", 160)
		};
		static async Task Main()
		{
			using var cts = new CancellationTokenSource();
			var bot = new TelegramBotClient("token", cancellationToken: cts.Token);
			var me = await bot.GetMe();
			bot.OnError += OnError;
			bot.OnMessage += OnMessage;
			bot.OnUpdate += OnUpdate;

			Console.WriteLine($"@{me.Username} is running... Press Enter to terminate");
			Console.ReadLine();
			cts.Cancel(); 

			async Task OnError(Exception exception, HandleErrorSource source)
			{
				Console.WriteLine(exception); 
			}

			async Task OnMessage(Message msg, UpdateType type)
			{
				if (msg.Text?.Trim() == "/start")
				{
					await bot.SendMessage(msg.Chat,
						"Добро пожаловать в наше кафе! \nВыберите действие:",
						replyMarkup: GetMainMenuMarkup());
				}
			}

			async Task OnUpdate(Update update)
			{
				if (update.CallbackQuery is not { } query) return;

				var chatId = query.Message!.Chat.Id;
				var data = query.Data!;

				await bot.AnswerCallbackQuery(query.Id); 

				if (data == "menu")
				{
					await ShowMenu(chatId, bot);
				}
				else if (data == "cart")
				{
					await ShowCart(chatId, bot);
				}
				else if (data == "clear_cart")
				{
					ActiveOrders.Remove(chatId);
					await bot.SendMessage(chatId, "Корзина очищена!", replyMarkup: GetMainMenuMarkup());
				}
				else if (data.StartsWith("add_"))
				{
					var index = int.Parse(data["add_".Length..]);
					var item = Menu[index];

					if (!ActiveOrders.TryGetValue(chatId, out var order))
						ActiveOrders[chatId] = order = new UserOrder();

					order.Items.Add(item);

					await bot.SendMessage(chatId,
						$"Добавлено: {item.Title} — {item.Price} ₽",
						replyMarkup: GetMarkup());
				}
				else if (data == "checkout")
				{
					if (!ActiveOrders.TryGetValue(chatId, out var order) || order.Items.Count == 0)
					{
						await bot.SendMessage(chatId, "Корзина пуста!");
						return;
					}

					ActiveOrders.Remove(chatId);

					await bot.SendMessage(chatId, "Заказ принят! Готовим...");

					var cookingTime = TimeSpan.FromSeconds(new Random().Next(10, 20));
					var timer = new System.Timers.Timer(cookingTime.TotalMilliseconds) { AutoReset = false };
					timer.Elapsed += async (_, __) =>
					{
						await SendCheck(chatId, order, bot);
						timer.Dispose();
					};
					timer.Start();
				}
				else if (data == "main")
				{
					await bot.SendMessage(chatId, "Главное меню:", replyMarkup: GetMainMenuMarkup());
				}
			}
		}

		private static ReplyMarkup GetMainMenuMarkup() => new InlineKeyboardMarkup(new[]
		{
			new[] { InlineKeyboardButton.WithCallbackData("Меню", "menu") },
			new[] { InlineKeyboardButton.WithCallbackData("Корзина", "cart") }
		});

		private static ReplyMarkup GetMarkup() => new InlineKeyboardMarkup(new[]
		{
			new[] { InlineKeyboardButton.WithCallbackData("Корзина", "cart") }
		});

		private static async Task ShowMenu(long chatId, TelegramBotClient bot )
		{
			var buttons = Menu.Select((item, i) =>
				InlineKeyboardButton.WithCallbackData($"{item.Title} — {item.Price} ₽", $"add_{i}"))
				.Chunk(2)
				.Append(new[] { InlineKeyboardButton.WithCallbackData("Назад", "main") });

			await bot.SendMessage(chatId, "Выберите блюдо:", replyMarkup: new InlineKeyboardMarkup(buttons));
		}

		private static async Task ShowCart(long chatId, TelegramBotClient bot)
		{
			if (!ActiveOrders.TryGetValue(chatId, out var order) || order.Items.Count == 0)
			{
				await bot.SendMessage(chatId, "Корзина пуста", replyMarkup: GetMainMenuMarkup());
				return;
			}

			var sb = new StringBuilder("Ваша корзина:\n\n");
			decimal total = 0;
			for (int i = 0; i < order.Items.Count; i++)
			{
				var item = order.Items[i];
				sb.AppendLine($"{i + 1}. {item}");
				total += item.Price;
			}
			sb.AppendLine($"\nИтого: {total} ₽");

			var markup = new InlineKeyboardMarkup(new[]
			{
				new[] { InlineKeyboardButton.WithCallbackData("Оформить заказ", "checkout") },
				new[] { InlineKeyboardButton.WithCallbackData("Очистить", "clear_cart") },
				new[] { InlineKeyboardButton.WithCallbackData("Назад", "main") }
			});

			await bot.SendMessage(chatId, sb.ToString(), replyMarkup: markup);
		}

		private static async Task SendCheck(long chatId, UserOrder order, TelegramBotClient bot)
		{
			var sb = new StringBuilder("Ваш заказ готов!\n\nЧек:\n");
			sb.AppendLine("═".PadRight(32, '═'));
			decimal total = 0;
			foreach (var item in order.Items)
			{
				sb.AppendLine($"{item.Title.PadRight(20)} {item.Price,8} ₽");
				total += item.Price;
			}
			sb.AppendLine("─".PadRight(32, '─'));
			sb.AppendLine($"Итого:{total,20} ₽");
			sb.AppendLine("═".PadRight(32, '═'));
			sb.AppendLine("Приятного аппетита!");

			await bot.SendMessage(chatId, sb.ToString());
		}
	}

}
