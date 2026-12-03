namespace BaroUiPreview
{
    /// <summary>
    /// Contract implemented by external preview scene assemblies passed via --scene-dll.
    /// </summary>
    public interface IBaroUiPreviewScene
    {
        string Name { get; }
        void RenderAll(BaroUiHost host, string outputDir);
    }
}
