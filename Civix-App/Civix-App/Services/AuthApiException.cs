using System;

namespace CivixApp.Services
{
    internal sealed class AuthApiException : Exception
    {
        internal AuthApiException(string message, bool accountCreated = false) : base(message)
        {
            AccountCreated = accountCreated;
        }

        internal bool AccountCreated { get; }
    }
}
