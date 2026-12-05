using System.Collections.Generic;

namespace NeptuneEvo.Utils;

public sealed class AdvertisementPublishQueue<T>
{
	private readonly Queue<T> chatFast = new Queue<T>();

	private readonly Queue<T> chat = new Queue<T>();

	private readonly Queue<T> notificationFast = new Queue<T>();

	private readonly Queue<T> notification = new Queue<T>();

	public int ChatCount => chatFast.Count + chat.Count;

	public int NotificationCount => notificationFast.Count + notification.Count;

	public int Count => ChatCount + NotificationCount;

	public void Enqueue(T item, bool notifications, bool fast)
	{
		Queue<T> queue;
		if (notifications)
		{
			queue = (fast ? notificationFast : notification);
		}
		else
		{
			queue = (fast ? chatFast : chat);
		}
		queue.Enqueue(item);
	}

	public bool TryDequeue(bool notifications, out T item)
	{
		Queue<T> queue = (notifications ? notificationFast : chatFast);
		Queue<T> queue2 = (notifications ? notification : chat);
		if (queue.Count > 0)
		{
			item = queue.Dequeue();
			return true;
		}
		if (queue2.Count > 0)
		{
			item = queue2.Dequeue();
			return true;
		}
		item = default;
		return false;
	}
}
