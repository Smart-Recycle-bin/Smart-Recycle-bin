
using FirebaseAdmin.Messaging;

namespace SmartBin.Services.Notifications
{
    public class FirebasePushService : IFirebasePushService
    {
        public async Task SendToDeviceAsync(
            string deviceToken,
            string title,
            string message,
            Dictionary<string, string>? data = null,
            CancellationToken cancellationToken = default)
        {
            var firebaseMessage = new Message
            {
                Token = deviceToken,
                Notification = new FirebaseAdmin.Messaging.Notification
                {
                    Title = title,
                    Body = message
                },
                Data = data
            };

            await FirebaseMessaging.DefaultInstance.SendAsync(
                firebaseMessage,
                cancellationToken
            );
        }

        public async Task SendToDevicesAsync(
            IEnumerable<string> deviceTokens,
            string title,
            string message,
            Dictionary<string, string>? data = null,
            CancellationToken cancellationToken = default)
        {
            var tokens = deviceTokens
                .Where(token => !string.IsNullOrWhiteSpace(token))
                .Distinct()
                .ToList();

            // Firebase multicast messages support up to 500 tokens.
            foreach (var batch in tokens.Chunk(500))
            {
                var firebaseMessage = new MulticastMessage
                {
                    Tokens = batch,
                    Notification = new FirebaseAdmin.Messaging.Notification
                    {
                        Title = title,
                        Body = message
                    },
                    Data = data
                };

                await FirebaseMessaging.DefaultInstance.SendEachForMulticastAsync(
                    firebaseMessage,
                    cancellationToken
                );
            }
        }
    }
}

