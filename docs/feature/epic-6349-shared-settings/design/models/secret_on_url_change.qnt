// S4 (M28, M19): a stored tracker secret, or OAuth grant, is only ever sent to the address it was entered for.
// Atoms: storedUrl ~ the connection's address option (Jira Url / Azure DevOps Url / Instance Url), compared after
// the normalization MergeOptions already applies; secretFor ~ the address the stored secret was last entered with
// (derived: a secret stored by a save that sent it); grantFor ~ OAuthCredential of the connection; version ~
// WorkTrackingSystemConnection.ConcurrencyToken; save ~ PUT worktrackingsystemconnections/{id};
// validate ~ POST worktrackingsystemconnections/validate; refresh ~ any connector call made with stored credentials.
module secret_on_url_change {
  val Urls = Set("a", "b")
  val NONE = "none"

  var storedUrl: str
  var secretFor: str
  var grantFor: str
  var version: int
  var sentTo: Set[(str, str)] // (address contacted, address the credential was entered for)

  action init = all {
    storedUrl' = "a", secretFor' = "a", grantFor' = "a", version' = 0, sentTo' = Set(),
  }

  // A save carries the whole connection: its address, whether the secret was typed again, and the version it read
  // (or none, from an old client). Changing the address without the secret is refused (400); a stale version 409.
  action save(newUrl: str, withSecret: bool, sentVersion: int): bool = all {
    sentVersion == version or sentVersion == -1,
    newUrl == storedUrl or withSecret,
    storedUrl' = newUrl,
    secretFor' = if (withSecret) newUrl else secretFor,
    // OAuth (M19): a changed address drops the grant; a new sign-in is needed before anything is fetched.
    grantFor' = if (newUrl != storedUrl) NONE else grantFor,
    version' = version + 1,
    sentTo' = sentTo,
  }

  // Validate an edited copy: with the secret typed, it is used for that address; without it, only the stored
  // address may be validated with the stored secret.
  action validate(url: str, withSecret: bool): bool = all {
    url == storedUrl or withSecret,
    sentTo' = sentTo.union(Set((url, if (withSecret) url else secretFor))),
    storedUrl' = storedUrl, secretFor' = secretFor, grantFor' = grantFor, version' = version,
  }

  action refresh = all {
    sentTo' = sentTo.union(Set((storedUrl, secretFor))),
    storedUrl' = storedUrl, secretFor' = secretFor, grantFor' = grantFor, version' = version,
  }

  action refreshOAuth = all {
    grantFor != NONE,
    sentTo' = sentTo.union(Set((storedUrl, grantFor))),
    storedUrl' = storedUrl, secretFor' = secretFor, grantFor' = grantFor, version' = version,
  }

  action signIn = all {
    grantFor' = storedUrl,
    storedUrl' = storedUrl, secretFor' = secretFor, version' = version, sentTo' = sentTo,
  }

  action step = any {
    nondet u = Urls.oneOf()
    nondet w = Set(true, false).oneOf()
    nondet v = Set(-1, version, version - 1).oneOf()
    any { save(u, w, v), validate(u, w) },
    refresh, refreshOAuth, signIn,
  }

  // The property the customer's security review asks for.
  val SecretStaysOnItsHost = sentTo.forall(p => p._1 == p._2)
}
