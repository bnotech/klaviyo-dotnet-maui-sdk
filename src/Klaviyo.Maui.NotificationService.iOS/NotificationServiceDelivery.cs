namespace Klaviyo.Maui.NotificationService.iOS;

internal sealed class NotificationServiceDelivery<TContent> where TContent : class
{
    private readonly object _gate = new();
    private Delivery? _active;

    public void Receive(TContent original, bool isKlaviyo, Func<TContent?> copy,
        Action<TContent, Action<TContent>> receive, Action<TContent, Action<TContent>> expire,
        Action<TContent, TContent> copyBadge, Action<TContent> complete)
    {
        var delivery = new Delivery(complete);
        lock (_gate)
            _active = delivery;

        void Finish(TContent content)
        {
            Action<TContent>? callback;
            lock (_gate)
            {
                callback = delivery.Complete;
                delivery.Complete = null;
                delivery.Expire = null;
                if (ReferenceEquals(_active, delivery))
                    _active = null;
            }
            callback?.Invoke(content);
        }

        if (!isKlaviyo || copy() is not { } rich || copy() is not { } fallback)
        {
            Finish(original);
            return;
        }

        receive(rich, Finish);
        // The pinned SDK updates the badge before returning; a timeout may already be pending.
        copyBadge(rich, fallback);

        Action? runExpiry = null;
        lock (_gate)
        {
            if (delivery.Complete is not null)
            {
                if (delivery.ExpiryRequested)
                    runExpiry = () => expire(fallback, Finish);
                else
                    delivery.Expire = () => expire(fallback, Finish);
            }
        }
        runExpiry?.Invoke();
    }

    public void Expire()
    {
        Action? runExpiry;
        lock (_gate)
        {
            if (_active is not { ExpiryRequested: false } delivery)
                return;

            delivery.ExpiryRequested = true;
            runExpiry = delivery.Expire;
            delivery.Expire = null;
        }
        runExpiry?.Invoke();
    }

    private sealed class Delivery(Action<TContent> complete)
    {
        public Action<TContent>? Complete = complete;
        public Action? Expire;
        public bool ExpiryRequested;
    }
}
