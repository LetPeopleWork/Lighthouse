module epic_a {
  // V-A model. keepTokens (do tokens survive switch off -> on?) is NOT decided: both values explored.
  type Outcome = Ok | RefusedOff | RefusedAuth | RefusedPerm | None

  type S = {
    switchOn: bool, signIn: bool,
    hasToken: bool, expired: bool, revoked: bool, foreign: bool, issuedUnderSignInOff: bool,
    hasPerm: bool, keepTokens: bool,
    last: Outcome, calls: int,
    tokenBeforeOff: bool,      // token existed when the switch last went off
    okAfterOffOn: bool,        // an Ok call used a token that predates an off period
    okStaleSession: bool,      // Ok while sign-in on, session started while sign-in off
    okAfterPermDrop: bool      // Ok although the permission was removed since the previous call
  }

  var s: S

  // Decision rule = confirmed facts: D9 switch, D15 own tokens (sign-in off = no sign-in), D16/A-P7 foreign refused, D11 RBAC
  pure def decide(x: S): Outcome =
    if (not(x.switchOn)) RefusedOff
    else if (x.signIn and (not(x.hasToken) or x.expired or x.revoked or x.foreign or x.issuedUnderSignInOff)) RefusedAuth
    else if (not(x.hasPerm)) RefusedPerm
    else Ok

  action init = nondet k = Set(true, false).oneOf()
    s' = { switchOn: false, signIn: true, hasToken: false, expired: false, revoked: false, foreign: false,
           issuedUnderSignInOff: false, hasPerm: true, keepTokens: k, last: None, calls: 0,
           tokenBeforeOff: false, okAfterOffOn: false, okStaleSession: false, okAfterPermDrop: false }

  action switchOnA = s' = { ...s, switchOn: true }
  action switchOffA = s' = { ...s, switchOn: false, tokenBeforeOff: s.hasToken,
                             revoked: if (s.keepTokens) s.revoked else (s.revoked or s.hasToken) }
  action issue = s' = { ...s, hasToken: true, expired: false, revoked: false, foreign: false, issuedUnderSignInOff: not(s.signIn) }
  action issueForeign = s' = { ...s, hasToken: true, expired: false, revoked: false, foreign: true, issuedUnderSignInOff: false }
  action expire = s' = { ...s, expired: true }
  action revoke = s' = { ...s, revoked: true }
  action signInOn = s' = { ...s, signIn: true }
  action signInOff = s' = { ...s, signIn: false }
  action dropPerm = s' = { ...s, hasPerm: false }
  action grantPerm = s' = { ...s, hasPerm: true }
  action call = {
    val r = decide(s)
    s' = { ...s, last: r, calls: s.calls + 1,
           okAfterOffOn: s.okAfterOffOn or (r == Ok and s.tokenBeforeOff),
           okStaleSession: s.okStaleSession or (r == Ok and s.signIn and s.issuedUnderSignInOff) }
  }

  action step = any { switchOnA, switchOffA, issue, issueForeign, expire, revoke, signInOn, signInOff, dropPerm, grantPerm, call }

  // Safety invariants (confirmed facts): must hold in every reachable state
  val noOkWhileOff = (decide(s) == Ok) implies s.switchOn
  val noOkWithoutPerm = (decide(s) == Ok) implies s.hasPerm
  val noOkBadTokenWhenSignInOn = (decide(s) == Ok and s.signIn) implies (s.hasToken and not(s.expired) and not(s.revoked) and not(s.foreign))
  val noOkForeignWhenSignInOn = not(s.signIn and s.foreign and decide(s) == Ok)
  val safety = noOkWhileOff and noOkWithoutPerm and noOkBadTokenWhenSignInOn and noOkForeignWhenSignInOn

  // Witness probes: expected to be VIOLATED; the counterexample trace is the scenario
  val w_oldTokenWorksAfterOffOn = not(s.okAfterOffOn)
  val w_refusedAuthAfterTwoCalls = not(s.last == RefusedAuth and s.calls >= 2)
  val w_refusedOffAfterTwoCalls = not(s.last == RefusedOff and s.calls >= 2)
  val w_refusedPermAfterTwoCalls = not(s.last == RefusedPerm and s.calls >= 2)
  val w_staleSessionAccepted = not(s.okStaleSession)
}
