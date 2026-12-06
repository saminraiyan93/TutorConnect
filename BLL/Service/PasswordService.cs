using DAL.EF.Tables;
using Microsoft.AspNetCore.Identity;

namespace BLL.Service;

public class PasswordService
{
    private readonly IPasswordHasher<User> passwordHasher;

    public PasswordService(IPasswordHasher<User> passwordHasher)
    {
        this.passwordHasher = passwordHasher;
    }

    public string HashPassword(User user, string password)
    {
        return passwordHasher.HashPassword(user, password);
    }

    public PasswordVerificationResult VerifyPassword(User user, string hashedPassword, string password)
    {
        try
        {
            return passwordHasher.VerifyHashedPassword(user, hashedPassword, password);
        }
        catch (ArgumentException)
        {
            return PasswordVerificationResult.Failed;
        }
    }
}
