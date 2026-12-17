using System;
using System.Threading.Tasks;

namespace Vcc.Nolvus.Core.Interfaces
{
    public interface INymphAuthService : INolvusService
    {
        bool IsSignedIn { get; }
        bool CanSignIn { get; }
        string SignedInEmail { get; }
        string Session { get; }
        Task<bool> SignIn(string Email, string Password);
        Task<string> GetCookie(bool ForceRefresh = false);
        void SignOut();
    }
}
