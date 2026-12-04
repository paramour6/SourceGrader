namespace SourceGrader.Api.Services.Exceptions;

/// <summary>
/// Expected business-rule failure raised by a service. Each subclass maps to one HTTP status code,
/// and will become a ServiceResult status when services are refactored to return results.
/// </summary>
public abstract class ServiceException(string message) : Exception(message);

/// <summary>
/// The requested entity does not exist (404).
/// </summary>
public class NotFoundException(string message) : ServiceException(message);

/// <summary>
/// The request conflicts with existing data or current state, e.g. duplicates or restricted deletes (409).
/// </summary>
public class ConflictException(string message) : ServiceException(message);

/// <summary>
/// The request data is invalid (400/422).
/// </summary>
public class InvalidRequestException(string message) : ServiceException(message);

/// <summary>
/// The caller is authenticated but not allowed to perform the action (403).
/// </summary>
public class ForbiddenException(string message) : ServiceException(message);

/// <summary>
/// The credentials are missing or wrong (401).
/// </summary>
public class UnauthorizedException(string message) : ServiceException(message);
