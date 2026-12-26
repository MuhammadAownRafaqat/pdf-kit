namespace PdfKit.Core;

/// <summary>
/// Base class for all errors that PDF Kit shows to the user as a clear message.
/// </summary>
public class PdfKitException : Exception
{
    public PdfKitException(string message) : base(message)
    {
    }

    public PdfKitException(string message, Exception innerException) : base(message, innerException)
    {
    }
}

/// <summary>
/// The file is not a PDF, or it is damaged.
/// </summary>
public sealed class PdfFileCorruptException : PdfKitException
{
    public PdfFileCorruptException(string message) : base(message)
    {
    }

    public PdfFileCorruptException(string message, Exception innerException) : base(message, innerException)
    {
    }
}

/// <summary>
/// The PDF is encrypted and no password was given.
/// </summary>
public sealed class PdfPasswordRequiredException : PdfKitException
{
    public PdfPasswordRequiredException(string message) : base(message)
    {
    }
}

/// <summary>
/// The PDF is encrypted and the given password is not correct.
/// </summary>
public sealed class PdfIncorrectPasswordException : PdfKitException
{
    public PdfIncorrectPasswordException(string message) : base(message)
    {
    }
}

/// <summary>
/// The page list or page range is not valid for this PDF.
/// </summary>
public sealed class InvalidPageSelectionException : PdfKitException
{
    public InvalidPageSelectionException(string message) : base(message)
    {
    }
}
