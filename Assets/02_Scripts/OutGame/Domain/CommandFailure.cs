// 명령이 실패한 이유를 구분한다.
public enum CommandFailure
{
    None = 0,
    AlreadySettled = 1,
    InsufficientBalance = 2,
    InsufficientStrength = 3,
    AlreadyRallied = 4,
    RallyInProgress = 5,
    BodyAlreadySold = 6,
    NotRallied = 7,
    BodyNotSold = 8,
    FinalStage = 9,
    NoCardOffer = 10,
    CardNotOffered = 11,
    MergeLocked = 12,
    InvalidMergePair = 13,
    MergeAlreadyReserved = 14,
    MergeNotReserved = 15,
    UpgradeLocked = 16,
    UpgradeMaxed = 17,
    OperationUnavailable = 18,
}
