namespace ImageConverter.Core.Enums;

public enum ReplacementDecision
{
    NotRequested = 0,
    Allowed = 1,
    RejectedOutputNotSmaller = 2,
    RejectedMinimumReductionNotReached = 3,
    RejectedUnsupportedSource = 4,
    RejectedRawSource = 5,
    RejectedAnimationLoss = 6,
    RejectedTransparencyLoss = 7,
    RejectedVerificationFailure = 8,
    RejectedBackupFailure = 9,
    RejectedUnsafePath = 10,
    RejectedCancelled = 11,
    Replaced = 12,
    Failed = 13
}
