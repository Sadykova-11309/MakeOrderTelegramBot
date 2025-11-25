using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MakeOrderTelegramBot
{
	public class MenuItem
	{
		public string Title { get; }
		public decimal Price { get; }

		public MenuItem(string title, decimal price)
		{
			Title = title;
			Price = price;
		}

		public override string ToString() => $"{Title} — {Price} ₽";
	}

	public class UserOrder
	{
		public List<MenuItem> Items { get; } = new();
	}
}
