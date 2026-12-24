#pragma warning disable 0108, 0109, 0114, 0169, 0414, 0649, 0618
namespace AutoGroupGenerator
{
    public partial class CommandQueue
    {
        public System.Int32 RemainingCommandCount { get; }
        public System.String Title { get; set; }
        public CommandQueue() {  }
        public CommandQueue(System.Action action, System.String info) {  }
        public void AddCommand(AutoGroupGenerator.Command command) {  }
        public void AddCommand(System.Action action, System.String info = null) {  }
        protected void ClearQueue() {  }
        public System.String ExecuteNextCommand() { return default; }
        public virtual void PostExecute() {  }
        public virtual void PreExecute() {  }
    }
}
