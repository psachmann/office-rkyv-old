## ADDED Requirements

### Requirement: Each failure is mapped by what its owner registered
The API SHALL turn a failure into a gRPC status by looking up the mapping registered for the failure's type, falling back to the nearest base type. A mapping SHALL be registered by the part of the API that owns the failure, a feature for its own and the API core for the rest, so that adding one changes no other. A mapping MAY decline a failure it does not cover, and the lookup then continues.

#### Scenario: A registered failure gets its status
- **WHEN** a feature has registered a mapping to `NOT_FOUND` for its failure type and a call fails with that type
- **THEN** the response status is `NOT_FOUND` with the API's fixed message and no details

#### Scenario: A refusal carries the reason its owner chose
- **WHEN** a feature has registered a mapping to `FAILED_PRECONDITION` with reason `archive_deleted` for its failure type and a call fails with that type
- **THEN** the response status is `FAILED_PRECONDITION` and its details contain an `ErrorInfo` with reason `archive_deleted`

#### Scenario: A more specific type wins over its base type
- **WHEN** mappings are registered for a failure type and for the base type it derives from, and a call fails with the derived type
- **THEN** the status is the one registered for the derived type

#### Scenario: A subtype of a mapped type is mapped too
- **WHEN** a mapping is registered for a failure type and a call fails with a type that derives from it and has no mapping of its own
- **THEN** the status is the one registered for the base type

#### Scenario: A failure with no registered mapping is internal
- **WHEN** a call fails with a type for which no mapping is registered, for it or for any of its base types
- **THEN** the response status is `INTERNAL` with the API's generic message and no details, and the failure is logged on the server with its exception

#### Scenario: A mapping may decline
- **WHEN** the mapping for a failure type declines because the failure is not what it covers, such as a cancellation that the client did not ask for, and no mapping for a base type claims it
- **THEN** the response status is `INTERNAL` and the failure is logged on the server

#### Scenario: Registered mappings take part in every service
- **WHEN** a failure of a registered type occurs in a unary call of one service and in a streaming call of another
- **THEN** both calls end with the status that the mapping defines

### Requirement: A mapping chooses only the status and its reason
A mapping SHALL be able to choose only the gRPC status code and, for `FAILED_PRECONDITION`, the stable reason code. The status message and the structure of the details SHALL be set by the API alone, from the status code, so that a mapping cannot put a failure's own text, or a text that varies with the client's language, into a status.

#### Scenario: A mapping cannot carry the failure's text
- **WHEN** a call fails with a registered failure type whose own message contains an identifier and a file path
- **THEN** the response status message is the fixed message of its status code and contains neither

#### Scenario: A reason is carried only with a failed precondition
- **WHEN** a call fails with a registered failure type that maps to `NOT_FOUND`
- **THEN** the response status carries no details

### Requirement: Conflicting mappings refuse to start the host
The API SHALL refuse to start when two mappings are registered for the same failure type, or when a mapping is registered for the root exception type, which would make the `INTERNAL` fallback unreachable. The refusal SHALL name the failure type.

#### Scenario: Two mappings for one failure type
- **WHEN** a host is composed with two mappings registered for the same failure type
- **THEN** the host fails to start, naming the failure type, and serves no call

#### Scenario: A mapping for every failure
- **WHEN** a host is composed with a mapping registered for the root exception type
- **THEN** the host fails to start, naming that type
