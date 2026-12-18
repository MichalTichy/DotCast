using DotCast.Infrastructure.AppUser;
using DotCast.Infrastructure.Messaging.Base;
using DotCast.SharedKernel.Messages;
using DotCast.SharedKernel.Models;
using DotCast.Infrastructure.CurrentUserProvider;
using DotCast.Infrastructure.Persistence.Repositories;
using Wolverine;

namespace DotCast.Library.Handlers
{
    public class AudioBookStorageMetadataUpdatedHandler(IRepository<AudioBook> repository, ICurrentUserProvider<UserInfo> userProvider) : IMessageHandler<AudioBookStorageMetadataUpdated>
    {
        public async Task Handle(AudioBookStorageMetadataUpdated message)
        {
            var audioBook = await repository.GetByIdAsync(message.AudioBookInfo.Id);
            if (audioBook == null)
            {
                var user = await userProvider.GetCurrentUserRequiredAsync();
                await repository.AddAsync(new AudioBook
                {
                    Id = message.AudioBookInfo.Id,
                    AudioBookInfo = message.AudioBookInfo,
                    AddedAtUtc = DateTime.UtcNow,
                    LibraryId = user.UsersLibraryName
                });
            }
            else
            {
                // A cover explicitly saved in the editor survives tag reprocessing.
                if (!string.IsNullOrWhiteSpace(audioBook.AudioBookInfo.ImageUrl))
                    message.AudioBookInfo.ImageUrl = audioBook.AudioBookInfo.ImageUrl;
                audioBook.AudioBookInfo = message.AudioBookInfo;
                await repository.UpdateAsync(audioBook);
            }
        }
    }
}
