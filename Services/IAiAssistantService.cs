
namespace VeterinerKlinigiRandevuTakip.Services
{
    public interface IAiAssistantService
    {
        Task<string> GenerateAnswerAsync(
            string question,
            string userDataJson,
            CancellationToken cancellationToken = default);
    }
}
