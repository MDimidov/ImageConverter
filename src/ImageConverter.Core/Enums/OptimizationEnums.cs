namespace ImageConverter.Core.Enums;

public enum OptimizationMode { FixedQuality = 0, TargetFileSize = 1 }
public enum TargetSizePolicy { BestEffort = 0, HardLimit = 1 }
public enum FileSizeUnit { KB = 0, MB = 1 }
public enum OptimizationWarningCode { None = 0, TargetNotAchieved = 1, DimensionsReduced = 2, MetadataMayAffectSize = 3, AttemptLimitReached = 4, DimensionLimitReached = 5 }
public enum OptimizationFailureCode { None = 0, TargetSizeInvalid = 1, TargetBelowMinimum = 2, TargetAboveMaximum = 3, UnsupportedOutputFormat = 4, AnimatedOutputIncompatible = 5, EncoderUnavailable = 6, QualityRangeInvalid = 7, DimensionLimitsInvalid = 8, AttemptLimitReached = 9, DimensionLimitReached = 10, OptimizationTimeout = 11, Cancelled = 12, TemporaryDirectoryFailure = 13, TrialEncodeFailure = 14, TrialMeasurementFailure = 15, NoValidCandidate = 16, HardLimitNotAchievable = 17, FinalVerificationFailure = 18, FinalFileExceedsHardLimit = 19 }
public enum OptimizationStage { PreparingImage = 0, Estimating = 1, EncodingAttempt = 2, MeasuringAttempt = 3, ReducingDimensions = 4, SelectingBestCandidate = 5, Finalizing = 6, Verifying = 7 }
