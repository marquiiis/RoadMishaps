using ICities;

namespace RoadMishaps
{
    public class DispatchMessage : IChirperMessage
    {
        private readonly string sender;
        private readonly string message;

        public DispatchMessage(string sender, string message)
        {
            this.sender = sender;
            this.message = message;
        }

        public string senderName
        {
            get { return sender; }
        }

        public string text
        {
            get { return message; }
        }

        public uint senderID
        {
            get { return 0; }
        }
    }
}
