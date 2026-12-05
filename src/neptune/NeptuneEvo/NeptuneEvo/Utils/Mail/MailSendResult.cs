namespace NeptuneEvo.Utils.Mail;

public class MailSendResult
{
	public bool Ok { get; set; }

	public string Error { get; set; } = "";

	public bool Retryable { get; set; }

	public string UserMessage
	{
		get
		{
			if (!(Error == "recipient_unavailable"))
			{
				return "Не удалось отправить письмо. Попробуйте позже.";
			}
			return "Почтовый ящик недоступен или не существует. Проверьте адрес почты.";
		}
	}

	public static MailSendResult Success => new MailSendResult
	{
		Ok = true
	};

	public static MailSendResult Fail(string error, bool retryable = false)
	{
		return new MailSendResult
		{
			Ok = false,
			Error = (error ?? ""),
			Retryable = retryable
		};
	}
}
