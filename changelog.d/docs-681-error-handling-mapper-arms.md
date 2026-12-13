### Changed

- Agent docs: the backend guide's error-handling list now names every exception the API maps to a
  status, adding the pending-deletion `409` and the Demo-teardown `503`. It also says both the
  not-linked and the pending-deletion `409` keep their own JSON shape instead of ProblemDetails, and
  places the error-handling middleware correctly, inside request logging. No product behavior changes.
