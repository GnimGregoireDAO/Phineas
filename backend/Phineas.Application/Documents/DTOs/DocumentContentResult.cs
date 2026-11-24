namespace Phineas.Application.Documents.DTOs;

public sealed record DocumentContentResult(Stream Content, string ContentType, string FileName);