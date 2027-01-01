namespace Vela.Avalonia.Gallery.Showcase;

/// <summary>
/// Common playback contract for animated Gallery showcase previews, ensuring consistent
/// play/pause/reset controls and a deterministic high-signal static showcase frame under ReducedMotion.
/// </summary>
public interface IGalleryPreview
{
    void Play();
    void Pause();
    void Reset();
    void ApplyStaticShowcaseFrame();
}
