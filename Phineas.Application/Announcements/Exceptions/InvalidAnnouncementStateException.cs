namespace Phineas.Application.Announcements.Exceptions;

public sealed class InvalidAnnouncementStateException() : Exception("The announcement status does not allow this operation.");