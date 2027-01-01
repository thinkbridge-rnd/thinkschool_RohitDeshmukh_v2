# Velocity HR v2: Hiring Design

## 1. Purpose
Velocity HR v2 covers one part of an HR system: hiring. A candidate applies for a job, HR reviews and scores the application,
books an interview, and selects or rejects the candidate. Everyone involved is informed by email.

This is My Previous Project that i think fits well to build here with fixes and features. Version 1 (Next.js and Python) showed four problems that this design solves:

| Problem in version 1 | Solution in version 2 |
|---|---|
| The candidate waits while the resume is scored | Slow work runs in the background |
| Any status can change to any other status | The application allows only valid steps |
| Two interviews can be booked for the same time | The database refuses a second booking |
| A failed email returns an error, although the interview is saved | The email is sent later and retried |

## 2. Architecture

    Angular web app --> API (Accounts | Jobs | Hiring | Notifications) --> SQL database, cache
                                        |
                                        +--> Service Bus --> Notifications --> email

- **Backend:** a modular monolith in .NET 10. It is one app with one deployment and one database.
- **Frontend:** a small Angular app in the same repository. It has a public part (job list, apply form) and an HR part
  (applications, score, interview, decision). It only calls the API and holds no business rules.
- **Inside a module:** clean architecture. The domain holds the rules and knows nothing about the database or HTTP.

## 3. Bounded contexts (modules)

| Module | Responsibility | Owns |
|---|---|---|
| **Accounts** | HR login with email and password | HR user, refresh token |
| **Jobs** | Adding, closing and listing jobs | Job |
| **Hiring** (the core) | Applications, scores, interviews and the decision | Application, Interview |
| **Notifications** | Sending the emails | Sent emails |

A module never reads the tables of another one. It asks through a small C# interface when it needs an answer now, and it uses an
event when the work can wait. Interviews belong to Hiring, because booking an interview also changes the application, and both
must be saved together.

## 4. Core aggregate: Application
It holds the candidate's details, the resume text, the score, the status and the interview.

    Submitted --> Reviewed --> InterviewBooked --> Selected
        |            |                |
        +------------+----------------+----------> Rejected

Rules:
1. Only an open job accepts applications, and one email address can apply only once for a job.
2. HR gives a score from 0 to 100. This moves the application to Reviewed.
3. An interview needs a reviewed application, a future time and a meeting link. HR can add up to 5 interviewer emails.
4. Nobody can have two interviews at the same time, neither HR nor an added interviewer. Interviews last 30 minutes and start at
   :00 or :30, so a unique index on email + start time is enough.
5. Only a candidate with a booked interview can be selected.
6. Selected and Rejected are final. Rejecting a candidate frees the interview time.
7. Only the HR user who owns the job can see its applications and change them.

## 6. Async flows
Every email starts with an event from the Hiring module:

| Event | Candidate | HR | Interviewers |
|---|---|---|---|
| ApplicationSubmitted | "We received your application" | "You have a new application" | - |
| InterviewBooked | Time and meeting link | Copy of the invitation | Time and meeting link |
| ApplicationSelected | "You are selected" | - | - |
| ApplicationRejected | A polite rejection | - | - |

The path is always the same:

    API saves the change + an outbox row (one transaction) --> relay --> Service Bus --> Notifications --> email

- **Nothing is lost:** when Service Bus is down, the row waits in the outbox.
- **Few duplicates:** each sent email is recorded by event and recipient, so a retry skips the people who already got it.
- **Failures are visible:** after 3 failed tries, a message goes to the dead-letter queue.

## 7. Cache and resilience
- **HybridCache for the open jobs:** everyone reads `GET /api/v1/jobs`, and it changes rarely. The list is kept in memory, and in
  Redis when the app runs in more than one copy. Adding or closing a job clears it. When many people ask at the same moment, only
  one request per copy reads the database. Applying always checks the job in the database, so a closed job never accepts an
  application because of an old list.
- **Polly for the email provider:** we do not control this service, so it can be slow or down. Each call has a timeout, and a circuit
  breaker stops the calls for a while when the provider keeps failing. A retry is used only when the provider accepts an
  idempotency key (event + recipient), so a second try cannot send the same email twice.

## 8. API

| Who | Endpoint |
|---|---|
| HR, login | `POST /api/v1/auth/login`, `/refresh`, `/logout` (only for email and password) |
| Everyone | `GET /api/v1/jobs`, `GET /api/v1/jobs/{id}`, `POST /api/v1/jobs/{id}/applications` |
| HR, jobs | `POST /api/v1/jobs`, `POST /api/v1/jobs/{id}/close`, `GET /api/v1/jobs/{id}/applications` |
| HR, applications | `GET /api/v1/applications/{id}`, and `PUT .../score`, `POST .../interview`, `POST .../select`, `POST .../reject` |

## 9. Later versions
- **AI screening:** a worker listens to ApplicationSubmitted and suggests a score. HR still decides. The AI call gets the same
  Polly protection as the emails.
- Moving or cancelling an interview, calendar sync, PDF resumes, shift planning and reports.
