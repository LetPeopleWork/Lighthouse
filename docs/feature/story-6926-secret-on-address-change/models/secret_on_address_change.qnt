// A stored tracker secret or sign-in is only ever sent to the address it was entered for.
// Extends the Epic's secret_on_url_change.qnt with: switching the sign-in method, saves that load and commit in two
// steps, and a token renewal that is running while the address changes.
module secret_on_address_change {
  pure val Urls = Set("a", "b")
  pure val NONE = "none"
  type Method = Token | OAuth

  // What a save loaded and what it will write.
  type Save = { from: str, target: str, method: Method, typed: bool, version: int }

  var url: str                  // the stored address, normalized
  var method: Method            // the stored sign-in method
  var secretFor: str            // the address the stored token was entered for, NONE when no token is stored
  var grantFor: str             // the address the stored sign-in was made for, NONE when no row is stored
  var grantRow: int             // the identity of the sign-in row; a new row gets a new number
  var version: int              // the connection's version
  var saves: Set[Save]          // saves that have loaded and not yet committed
  var renewal: { on: bool, row: int, grantFor: str } // a token renewal that has read its row and not yet written it
  var sent: Set[(str, str)]     // (address contacted, address the credential was entered for)

  action init = all {
    url' = "a", method' = Token, secretFor' = "a", grantFor' = NONE, grantRow' = 0, version' = 0,
    saves' = Set(), renewal' = { on: false, row: 0, grantFor: NONE }, sent' = Set(),
  }

  // The judgement: an unchanged address needs nothing; a changed one needs the token of the method being saved.
  // OAuth needs no typed secret, because the save signs the connection out.
  pure def allowed(from: str, target: str, m: Method, typed: bool): bool =
    from == target or m == OAuth or typed

  action open(target: str, m: Method, typed: bool): bool = all {
    allowed(url, target, m, typed),
    saves.size() < 2,
    version < 5,
    saves' = saves.union(Set({ from: url, target: target, method: m, typed: typed, version: version })),
    url' = url, method' = method, secretFor' = secretFor, grantFor' = grantFor, grantRow' = grantRow,
    version' = version, renewal' = renewal, sent' = sent,
  }

  // One transaction: only what differs from the loaded values is written, and only over the loaded version.
  action commit(s: Save): bool = all {
    s.version == version,
    val changed = s.from != s.target
    all {
      url' = if (changed) s.target else url,
      method' = s.method,
      secretFor' = if (s.typed) s.target else if (changed) NONE else secretFor,
      grantFor' = if (changed) NONE else grantFor,
    },
    version' = version + 1,
    saves' = saves.exclude(Set(s)),
    grantRow' = grantRow, renewal' = renewal, sent' = sent,
  }

  action dropSave(s: Save): bool = all {
    s.version != version,
    saves' = saves.exclude(Set(s)),
    url' = url, method' = method, secretFor' = secretFor, grantFor' = grantFor, grantRow' = grantRow,
    version' = version, renewal' = renewal, sent' = sent,
  }

  // A typed token is used for the address it was typed with; the stored token or sign-in only for the stored address.
  action validate(target: str, m: Method, typed: bool): bool = all {
    if (m == OAuth) target == url and grantFor != NONE
    else typed or (target == url and secretFor != NONE),
    sent' = sent.union(Set((target, if (m == OAuth) grantFor else if (typed) target else secretFor))),
    url' = url, method' = method, secretFor' = secretFor, grantFor' = grantFor, grantRow' = grantRow,
    version' = version, saves' = saves, renewal' = renewal,
  }

  // Any call of an update run: address and credential are read together.
  action fetch = all {
    if (method == OAuth) grantFor != NONE else secretFor != NONE,
    sent' = sent.union(Set((url, if (method == OAuth) grantFor else secretFor))),
    url' = url, method' = method, secretFor' = secretFor, grantFor' = grantFor, grantRow' = grantRow,
    version' = version, saves' = saves, renewal' = renewal,
  }

  // Sign-in writes over the row that is there, or adds a row with a new identity.
  action signIn = all {
    method == OAuth,
    grantRow < 4,
    grantRow' = if (grantFor == NONE) grantRow + 1 else grantRow,
    grantFor' = url,
    url' = url, method' = method, secretFor' = secretFor, version' = version, saves' = saves, renewal' = renewal, sent' = sent,
  }

  action beginRenewal = all {
    grantFor != NONE, not(renewal.on),
    renewal' = { on: true, row: grantRow, grantFor: grantFor },
    url' = url, method' = method, secretFor' = secretFor, grantFor' = grantFor, grantRow' = grantRow,
    version' = version, saves' = saves, sent' = sent,
  }

  // The renewal writes its tokens over the row it read; a deleted row takes nothing back.
  action endRenewal = all {
    renewal.on,
    grantFor' = if (grantFor != NONE and grantRow == renewal.row) renewal.grantFor else grantFor,
    renewal' = { on: false, row: 0, grantFor: NONE },
    url' = url, method' = method, secretFor' = secretFor, grantRow' = grantRow,
    version' = version, saves' = saves, sent' = sent,
  }

  action step = {
    nondet u = Urls.oneOf()
    nondet m = Set(Token, OAuth).oneOf()
    nondet t = Set(true, false).oneOf()
    any {
      open(u, m, t),
      validate(u, m, t),
      all { saves != Set(), nondet s = saves.oneOf() any { commit(s), dropSave(s) } },
      fetch, signIn, beginRenewal, endRenewal,
    }
  }

  val SecretStaysOnItsHost = sent.forall(p => p._1 == p._2)
  val StoredCredentialsFitTheAddress = secretFor.in(Set(NONE, url)) and grantFor.in(Set(NONE, url))

  // A save that would move the address without the token of the method it saves is refused before it writes anything.
  val NoSaveMovesTheAddressWithoutItsToken =
    saves.forall(s => s.from == s.target or s.method == OAuth or s.typed)

  pure val allSaves: Set[Save] =
    tuples(Urls, Urls, Set(Token, OAuth), Set(true, false), 0.to(4))
      .map(((f, t, m, y, v)) => { from: f, target: t, method: m, typed: y, version: v })
  pure val renewals = tuples(Set(true, false), 0.to(4), Urls.union(Set(NONE)))
    .map(((o, r, g)) => { on: o, row: r, grantFor: g })

  // Strong enough to hold after every step from any state it admits, so the checked properties hold for any number of
  // steps within the version and sign-in counters.
  val Holds = and {
    url.in(Urls),
    method.in(Set(Token, OAuth)),
    secretFor.in(Urls.union(Set(NONE))),
    grantFor.in(Urls.union(Set(NONE))),
    grantRow.in(0.to(4)),
    version.in(0.to(5)),
    saves.in(allSaves.powerset()),
    renewal.in(renewals),
    sent.in(tuples(Urls, Urls.union(Set(NONE))).powerset()),
    SecretStaysOnItsHost,
    StoredCredentialsFitTheAddress,
    NoSaveMovesTheAddressWithoutItsToken,
    saves.forall(s => s.version <= version and (s.version == version implies s.from == url)),
    renewal.on implies renewal.row <= grantRow and
      ((grantFor != NONE and grantRow == renewal.row) implies renewal.grantFor == grantFor),
  }

  // Refuted on purpose, to show that the changed address is reachable with each kind of credential in use.
  val NoTokenEverReachesTheNewAddress = not(method == Token and sent.contains(("b", "b")) and url == "b")
  val NoSignInEverReachesTheNewAddress = not(method == OAuth and grantFor == "b" and sent.contains(("b", "b")))
}
