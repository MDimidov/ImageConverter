namespace ImageConverter.Core.Enums;

public enum ReplacementFailureCode
{
    None = 0,
    InvalidPolicy = 1,
    MissingSourceSize = 2,
    ZeroByteSource = 3,
    MissingOutputSize = 4,
    ZeroByteOutput = 5,
    UnsupportedSourceFormat = 6,
    RawSourceRejected = 7,
    AnimationLossRejected = 8,
    TransparencyLossRejected = 9,
    VerificationFailed = 10,
    UnsafePath = 11,
    BackupFailed = 12,
    Cancelled = 13,
    AtomicReplaceFailed = 14,
    TargetNotAchieved = 15,
    HardLimitExceeded = 16,
    OptimizationFailed = 17,
    FinalCandidateUnverified = 18
}
