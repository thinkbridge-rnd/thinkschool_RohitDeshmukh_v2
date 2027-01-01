namespace VelocityHR.Contracts;

// The Hiring module sends these through the outbox and Service Bus. They carry ids only, no personal data.
public sealed record ApplicationSubmitted(int ApplicationId);
public sealed record InterviewBooked(int ApplicationId);
public sealed record ApplicationSelected(int ApplicationId);
public sealed record ApplicationRejected(int ApplicationId);
