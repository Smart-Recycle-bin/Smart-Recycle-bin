
using FirebaseAdmin;
using Google.Apis.Auth.OAuth2;

namespace SmartBin.Firebase
{
    public static class FirebaseInitializer
    {
        private static readonly object InitLock = new();

        public static void Initialize(IConfiguration configuration)
        {
            if (FirebaseApp.DefaultInstance != null)
                return;

            lock (InitLock)
            {
                if (FirebaseApp.DefaultInstance != null)
                    return;

                var serviceAccountPath = configuration[
                    "Firebase:ServiceAccountPath"
                ];

                if (string.IsNullOrWhiteSpace(serviceAccountPath))
                {
                    throw new InvalidOperationException(
                        "Firebase Service Account path is not configured."
                    );
                }

                if (!File.Exists(serviceAccountPath))
                {
                    throw new FileNotFoundException(
                        "Firebase Service Account file was not found.",
                        serviceAccountPath
                    );
                }

                FirebaseApp.Create(new AppOptions
                {
                    Credential = GoogleCredential.FromFile(serviceAccountPath)
                });
            }
        }
    }
}

