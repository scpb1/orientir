using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Xml;
using SharpVectors.Converters;
using SharpVectors.Renderers.Wpf;

namespace Orientir.Desktop.Services;

internal sealed class UiAssetService : IUiAssetService
{
    private ImageSource? _maleStudentAvatar;
    private ImageSource? _femaleStudentAvatar;

    public ImageSource GetIcon(string resourceKey) => GetResource<ImageSource>(resourceKey);

    public Brush GetPriorityBrush(int priority) => priority switch
    {
        3 => GetResource<Brush>("PriorityRiskBrush"),
        2 => GetResource<Brush>("PriorityAttentionBrush"),
        1 => GetResource<Brush>("PriorityMonitoringBrush"),
        _ => GetResource<Brush>("PriorityNormalBrush")
    };

    /// <summary>
    /// Аватары из ТЗ (<c>Assets/StudentAvatars/*.svg</c> через SharpVectors); при ошибке — встроенные DrawingImage из ресурсов.
    /// </summary>
    public ImageSource GetStudentAvatar(bool isMale)
    {
        try
        {
            return isMale
                ? _maleStudentAvatar ??= LoadTzStudentSvg("Assets/StudentAvatars/MaleStudent.svg")
                : _femaleStudentAvatar ??= LoadTzStudentSvg("Assets/StudentAvatars/FemaleStudent.svg");
        }
        catch (IOException)
        {
            return GetVectorFallback(isMale);
        }
        catch (InvalidOperationException)
        {
            return GetVectorFallback(isMale);
        }
        catch (NotSupportedException)
        {
            return GetVectorFallback(isMale);
        }
        catch (XmlException)
        {
            // Пустой/битый SVG или ресурс не встроился в сборку — SharpVectors даёт «Root element is missing».
            return GetVectorFallback(isMale);
        }
    }

    private static ImageSource GetVectorFallback(bool isMale) =>
        GetResource<ImageSource>(isMale ? "MaleAvatar" : "FemaleAvatar");

    private static DrawingImage LoadTzStudentSvg(string componentPath)
    {
        var fileName = Path.GetFileName(componentPath);
        var diskPath = Path.Combine(AppContext.BaseDirectory, "Assets", "StudentAvatars", fileName);

        // Сначала файл рядом с exe (CopyToOutputDirectory): pack URI иногда даёт пустой поток при чтении SVG.
        var uri = File.Exists(diskPath)
            ? new Uri(diskPath, UriKind.Absolute)
            : new Uri($"pack://application:,,,/Orientir.Desktop;component/{componentPath}", UriKind.Absolute);

        using var reader = new FileSvgReader(new WpfDrawingSettings(), false);
        reader.Read(uri);

        if (reader.Drawing is not DrawingGroup group)
            throw new InvalidOperationException("SVG не удалось преобразовать в DrawingGroup.");

        if (group.Children.Count == 0)
            throw new InvalidOperationException("SVG не содержит отрисовки.");

        group.Freeze();

        var image = new DrawingImage(group);
        image.Freeze();

        return image;
    }

    private static T GetResource<T>(string key) where T : class
    {
        if (System.Windows.Application.Current.TryFindResource(key) is T resource)
            return resource;

        throw new InvalidOperationException($"Ресурс '{key}' не найден.");
    }
}
