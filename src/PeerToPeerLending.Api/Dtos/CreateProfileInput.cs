using PeerToPeerLending.Core;

namespace PeerToPeerLending.Api.Dtos
{
    public sealed record CreateProfileInput(string Id, string FullName, string OwnerId, ParticipantRole Role, string Region, string Language)
    {

    }
}
