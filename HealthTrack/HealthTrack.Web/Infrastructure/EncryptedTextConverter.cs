using System.Security.Cryptography;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace HealthTrack.Web.Infrastructure;

/// <summary>Encrypts text on its way into the database and decrypts it on the way out.</summary>
public class EncryptedTextConverter : ValueConverter<string, string>
{
    public const string UnreadableText = "This text can't be read on this computer.";

    public EncryptedTextConverter(IDataProtector protector)
        : base(plain => protector.Protect(plain), stored => Decrypt(protector, stored))
    {
    }

    /// <summary>A database copied from another computer has text this one holds no key for, so show a message instead of failing.</summary>
    private static string Decrypt(IDataProtector protector, string stored)
    {
        try
        {
            return protector.Unprotect(stored);
        }
        catch (CryptographicException)
        {
            return UnreadableText;
        }
    }
}
