### Changed

- Agent docs and code comments: the `dotnet-api` agent now points to the backend guide's full
  exception-to-status map instead of a partial copy, and names both `409` responses that keep their
  own JSON shape. The error-handling middleware's summary and its registration comment now describe
  the pending-deletion response and place the middleware correctly, inside request logging. No
  product behavior changes.
