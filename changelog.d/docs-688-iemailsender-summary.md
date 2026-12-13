### Changed

- Code comments: the `IEmailSender` summary now names all three email senders in the order the API
  picks them: the Development file drop when `DEV_MAIL_DROP_PATH` is set (set outside Development,
  startup fails), otherwise Azure Communication Services when `ACS_CONNECTION_STRING` is set,
  otherwise the logging fallback, which sends nothing. No product behavior changes.
