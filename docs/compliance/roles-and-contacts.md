---
title: Roles and Contacts
layout: home
parent: Compliance
nav_order: 1
---

# CRA Roles and Security Contacts

This document defines the roles and contacts responsible for CRA compliance and security vulnerability management for Lighthouse.

## Manufacturer Information

| Field | Value |
|-------|-------|
| **Legal Entity** | LetPeopleWork GmbH |
| **Address** | Mühlackerstrasse 108, 8046 Zürich, Switzerland |
| **Website** | [https://letpeople.work](https://letpeople.work) |
| **Product** | Lighthouse |
| **Product Website** | [https://letpeople.work/lighthouse](https://letpeople.work/lighthouse) |

## Security Contacts

### Vulnerability Reporting (Public)

| Channel | Contact |
|---------|---------|
| **Email** | [security@letpeople.work](mailto:security@letpeople.work) |
| **Expected Response** | Acknowledgement within 5 business days |

### PSIRT (Product Security Incident Response Team)

| Role | Name | Email |
|------|------|-------|
| **PSIRT Contact (Main)** | Benjamin Huser-Berta | benjamin@letpeople.work |
| **PSIRT Contact (Backup)** | Peter Zylka-Greger | peter@letpeople.work |

## CRA Compliance Roles

| Role | Assignee | Responsibilities |
|------|----------|------------------|
| **CRA Compliance Owner** | Benjamin Huser-Berta | Overall CRA conformance, Declaration of Conformity signatory, audit liaison |
| **PSIRT Contact** | Benjamin Huser-Berta | Vulnerability intake, triage, disclosure coordination |
| **PSIRT Backup** | Peter Zylka-Greger | Backup for all PSIRT functions when primary is unavailable |
| **Engineering Representative** | Benjamin Huser-Berta, Peter Zylka-Greger | Technical implementation of security controls, fixes, and SBOM generation |

## CRA Reporting (ENISA)

| Field | Value |
|-------|-------|
| **Reporting channel** | ENISA Single Reporting Platform (SRP), <https://portal.cra-srp.enisa.europa.eu> |
| **Member state** | Germany (decided 2026-12-18; see [PSIRT Process](./psirt-process.html#where-we-report)) |
| **Submitted by** | PSIRT Contact (Main); PSIRT Contact (Backup) when the Main is unavailable |

## Escalation Path

1. **Vulnerability reports** → PSIRT Contact (Main) → PSIRT Contact (Backup)
   - Actively exploited vulnerability or severe incident → CRA report to ENISA within 24 h (see [PSIRT Process](./psirt-process.html#cra-reporting-enisa-srp))
2. **Compliance questions** → CRA Compliance Owner
3. **Technical security issues** → Engineering Representative

## Contact Availability

LetPeopleWork GmbH is a small company (2 persons) with limited capacity. Response times are best-effort targets; see [Security Update Policy](./security-update-policy.html) for details.

---

**Document Version**: 1.1  
**Last Updated**: 2026-12-18  
**Next Review**: 2027-12-18
