using UnityEngine;

namespace Dustline.Online
{
    // Where the server is: Resources/ServerConfig. Without the asset, or without an address, the game runs on the device alone
    // as it always did. Nothing in here is a secret: whatever ships with the app can be read by anybody.
    [CreateAssetMenu(menuName = "Dustline/Server Config")]
    public sealed class ServerConfig : ScriptableObject
    {
        public string host = "";
        public int port = 443;
        // public key of the game server, only tells it which game asks
        public string serverKey = "";

        public bool IsSet => !string.IsNullOrWhiteSpace(host);

        // Null: no server.
        public static IBackend Backend()
        {
#if UNITY_EDITOR
            if (UnityEditor.EditorPrefs.GetBool(FakeKey, false))
                return new FakeBackend(new FakeServer(true));
#endif
            var config = Resources.Load<ServerConfig>("ServerConfig");
            return config != null && config.IsSet ? new HttpBackend(config.host, config.port, config.serverKey, Application.version) : null;
        }

        // editor only: play against the server in memory (menu Dustline > Online)
        public const string FakeKey = "Dustline.FakeServer";
    }
}
