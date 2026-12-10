namespace EzCondo.BackEndServer.Services.AccountInvitations;

public interface ITemporaryPasswordGenerator
{
    string Generate(int length = 16);
}