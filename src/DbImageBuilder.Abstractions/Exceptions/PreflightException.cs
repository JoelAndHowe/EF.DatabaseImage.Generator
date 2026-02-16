using System;

namespace DbImageBuilder.Abstractions.Exceptions;

public sealed class PreflightException : Exception
{
    public PreflightException(string message) : base(message) { }
    public PreflightException(string message, Exception inner) : base(message, inner) { }
}