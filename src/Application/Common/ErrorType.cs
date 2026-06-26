namespace Application.Common;

// Classifies an Error so the Presentation layer can map it to an HTTP status.
public enum ErrorType
{
    Failure = 0,
    Validation = 1,
    NotFound = 2
}
