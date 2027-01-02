namespace BuildMore.Application.Exceptions;

/// <summary>
/// Why a request was refused. It is returned as "code" in the problem details, and the frontend shows its own Georgian or
/// English text for it.
/// </summary>
public enum ErrorCode
{
    NameRequired,
    AmountRequired,
    BuyerRequired,
    TextTooLong,
    NumberInvalid,
    AreaInvalid,
    PriceInvalid,
    RateInvalid,
    DateInvalid,
    UnknownValue,
    NameTaken,
    UnitNumberTaken,
    UnitHasDeal,
    CategoryMissing,
    CategoryInUse,
    LastCategory,
    NothingSelected,
    TooManyRows,
    FileMissing,
    FileUnreadable,
    WorkbookUnknown,
    PictureUnreadable,
    FileTypeNotAllowed,
    FileTooLarge,
    ParentDeleted,
    QuestionRequired,
    ChatNotConfigured,
    ChatKeyRejected,
    ChatLimitReached,
    ChatBusy,
    ChatUnavailable,
    DraftChanged,
    DraftClosed,
}
