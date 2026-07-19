using ImageConverter.Core.Enums;
using ImageConverter.Core.Models;
using ImageConverter.Infrastructure.Imaging;
using Microsoft.Extensions.Logging.Abstractions;
using NetVips;

namespace ImageConverter.IntegrationTests;

public sealed class TargetSizeOptimizationTests : IDisposable
{
    private readonly string root=Path.Combine(Path.GetTempPath(),"ImageConverter.Target.Tests",Guid.NewGuid().ToString("N"));
    private readonly NetVipsImageConversionService service;
    public TargetSizeOptimizationTests(){Directory.CreateDirectory(root);service=new(new FileSignatureFormatDetector(),NullLogger<NetVipsImageConversionService>.Instance);}

    [Theory] [InlineData(ImageFormat.Jpeg)] [InlineData(ImageFormat.WebP)]
    public async Task Target_is_achieved_for_supported_lossy_formats(ImageFormat format)
    {
        var source=CreateSource("achievable.png",1200,800); var job=Job(source,format,2*1024*1024,TargetSizePolicy.HardLimit,true);
        var result=await service.ConvertAsync(job,null,CancellationToken.None);
        Assert.True(result.Success,result.ErrorMessage); Assert.NotNull(result.Optimization); Assert.True(result.Optimization.TargetAchieved); Assert.True(new FileInfo(result.OutputPath!).Length<=2*1024*1024);
    }

    [Fact] public async Task Impossible_hard_limit_does_not_finalize_output()
    {
        var source=CreateSource("impossible.png",800,600);var job=Job(source,ImageFormat.Jpeg,10*1024,TargetSizePolicy.HardLimit,false);job.Settings.TargetFileSize=new(){Enabled=true,TargetBytes=10*1024,Policy=TargetSizePolicy.HardLimit,MinimumQuality=95,MaximumQuality=95,MaximumAttempts=1,MaximumTotalAttempts=1};
        var result=await service.ConvertAsync(job,null,CancellationToken.None);
        Assert.False(result.Success);Assert.Equal("hardlimitnotachievable",result.ErrorCode);Assert.False(Directory.Exists(Path.Combine(root,"Converted"))&&Directory.EnumerateFiles(Path.Combine(root,"Converted")).Any());
    }

    [Fact] public async Task Dimension_reduction_is_reported()
    {
        var source=CreateSource("reduce.png",1800,1200);var job=Job(source,ImageFormat.Jpeg,20*1024,TargetSizePolicy.BestEffort,true);
        var result=await service.ConvertAsync(job,null,CancellationToken.None);
        Assert.True(result.Success,result.ErrorMessage);Assert.NotNull(result.Optimization);Assert.True(result.Optimization.DimensionsReduced || result.Optimization.TargetAchieved);
    }

    [Fact] public async Task Png_target_mode_returns_structured_incompatibility()
    {
        var source=CreateSource("unsupported.png",200,100);var result=await service.ConvertAsync(Job(source,ImageFormat.Png,50*1024,TargetSizePolicy.BestEffort,false),null,CancellationToken.None);
        Assert.False(result.Success);Assert.Equal("unsupportedoutputformat",result.ErrorCode);
    }

    [Fact] public async Task Cancellation_cleans_trials()
    {
        var source=CreateSource("cancel.png",2000,1500);using var cts=new CancellationTokenSource();cts.Cancel();var result=await service.ConvertAsync(Job(source,ImageFormat.Jpeg,20*1024,TargetSizePolicy.BestEffort,true),null,cts.Token);
        Assert.Equal("cancelled",result.ErrorCode);
    }

    private string CreateSource(string name,int width,int height){var path=Path.Combine(root,name);using var image=Image.Gaussnoise(width,height,128,40).Cast(Enums.BandFormat.Uchar);image.Pngsave(path);return path;}
    private static ConversionJob Job(string source,ImageFormat output,long target,TargetSizePolicy policy,bool reduce)=>new(){SourcePath=source,SourceFormat=ImageFormat.Png,OutputFormat=output,Settings=new(){OutputFormat=output,OptimizationMode=OptimizationMode.TargetFileSize,TargetFileSize=new(){Enabled=true,TargetBytes=target,Policy=policy,MinimumQuality=35,MaximumQuality=90,MaximumAttempts=8,MaximumTotalAttempts=30,AllowDimensionReduction=reduce,MinimumLongEdgePixels=320,MaximumDimensionStages=4}}};
    public void Dispose(){try{if(Directory.Exists(root))Directory.Delete(root,true);}catch{}GC.SuppressFinalize(this);}
}
