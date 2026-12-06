# API

All protected endpoints require a bearer token returned by `/api/auth/login`.

| Method | Route | Role |
|---|---|---|
| POST | `/api/users/register` | Anonymous |
| POST | `/api/auth/login` | Anonymous |
| POST | `/api/assignments` | Instructor |
| GET | `/api/assignments` | Student or Instructor |
| POST | `/api/assignments/{assignmentId}/accept` | Student |
| POST | `/api/submissions` | Student |
| GET | `/api/assignments/{assignmentId}/submissions` | Instructor |
| PUT | `/api/submissions/{submissionId}/review` | Instructor |
| GET | `/api/submissions/{submissionId}/history` | Instructor |
| GET | `/api/submissions/{submissionId}/timeliness` | Student |
| GET | `/api/assignments/{assignmentId}/students/{studentId}/most-recent-submission` | Student |

Duplicate acceptance returns `409 Conflict`. Invalid roles and repository URLs return `400 Bad Request`.
