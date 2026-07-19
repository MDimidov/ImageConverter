using ImageConverter.Core.Interfaces;
using ImageConverter.Core.Models;
using Microsoft.Extensions.Logging;
using NetVips;

namespace ImageConverter.Infrastructure.Imaging;

public sealed class NetVipsComparisonPreviewService(ILogger<NetVipsComparisonPreviewService> logger) : IComparisonPreviewService
{
    public async Task<ComparisonPreview> CreateAsync(ComparisonRequest request, CancellationToken token)
    {
        if (!File.Exists(request.SourcePath) || !File.Exists(request.OutputPath)) throw new FileNotFoundException("Comparison source or output is missing.");
        try
        {
            return await Task.Run(() => { token.ThrowIfCancellationRequested(); using var s=Image.Thumbnail(request.SourcePath,request.MaximumDimension,height:request.MaximumDimension,size:Enums.Size.Down); token.ThrowIfCancellationRequested(); using var o=Image.Thumbnail(request.OutputPath,request.MaximumDimension,height:request.MaximumDimension,size:Enums.Size.Down); var labels=new List<string>();if(request.RawEmbeddedPreview)labels.Add("RAW source shown using its embedded preview.");if(request.StaticAnimationFrame)labels.Add("Animation comparison uses representative static frames.");return new ComparisonPreview{SourceBytes=s.PngsaveBuffer(),OutputBytes=o.PngsaveBuffer(),SourceDimensions=new(s.Width,s.Height),OutputDimensions=new(o.Width,o.Height),Labels=labels};},token);
        }
        catch(Exception ex) when(ex is not OperationCanceledException){logger.LogWarning(ex,"Comparison preview generation failed.");throw new InvalidOperationException("Comparison preview could not be generated.",ex);}
    }
}
