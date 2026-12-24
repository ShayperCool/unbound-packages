using UnityEngine.UIElements;

namespace Unity.Services.Core.Editor.Environments.UI
{
    public class EnvironmentView : VisualElement
    {
        private readonly Label _environmentLabel;

        public EnvironmentView()
        {
            _environmentLabel = new Label("production");
            Add(_environmentLabel);
        }

        public void Bind(IEnvironmentsApi environmentService)
        {
            if (environmentService == null)
            {
                return;
            }
            _environmentLabel.text = environmentService.ActiveEnvironmentName ?? "production";
        }
    }
}
