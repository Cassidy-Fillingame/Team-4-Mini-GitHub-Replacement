# Architecture Decision Records (ADRs)

## ADR-001: Layered Architecture

### Status

Accepted

### Context

The project requires separation of concerns between presentation, business logic, and data access.

### Decision

The system will use a layered architecture consisting of:

- Presentation Layer
- Application Layer
- Domain Layer
- Infrastructure Layer

### Consequences

#### Positive

- Improved maintainability
- Easier testing
- Clear separation of responsibilities

#### Negative

- Additional project complexity

---

## ADR-002: PostgreSQL Database

### Status

Accepted

### Context

The application requires persistent storage for assignment submissions and related data.

### Decision

PostgreSQL will be used as the primary relational database.

### Consequences

#### Positive

- Open-source
- Reliable relational database
- Strong Entity Framework support

#### Negative

- Requires database configuration and deployment

---

## ADR-003: Background Processing

### Status

Accepted

### Context

Some operations may require processing outside the main API request cycle.

### Decision

A background worker service will handle long-running or asynchronous tasks.

### Consequences

#### Positive

- Improved responsiveness
- Separation of processing responsibilities
- Scalable design

#### Negative

- Additional component to maintain