using System.Windows.Media;

namespace Orientir.Desktop.Services;

public interface IUiAssetService
{
    ImageSource GetIcon(string resourceKey);
    Brush GetPriorityBrush(int priority);
    ImageSource GetStudentAvatar(bool isMale);
}
