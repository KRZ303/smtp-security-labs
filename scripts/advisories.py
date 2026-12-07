#!/usr/bin/env python3
"""Collect public advisory metadata for the pinned SMTP dependency."""

import gzip
import hashlib
import json
import urllib.error
import urllib.parse
import urllib.request
from concurrent.futures import ThreadPoolExecutor, as_completed
from datetime import datetime, timezone
from pathlib import Path


ROOT = Path(__file__).resolve().parents[1]
PACKAGES = {
    "Nager.SmtpServerCore": "12.2.0",
    "SmtpServer": "11.1.0",
    "System.IO.Pipelines": "10.0.8",
    "MailKit": "4.17.0",
    "MimeKit": "4.17.0",
    "Microsoft.NETCore.App.Runtime.osx-arm64": "10.0.15",
    "Microsoft.NETCore.App.Runtime.linux-x64": "10.0.15",
}
COMMIT = "9b7e63fb69bc37ae340a980b02256a451b981e7a"


def fetch(url, query=None, payload=None):
    if query:
        url += "?" + urllib.parse.urlencode(query)
    headers = {
        "User-Agent": "smtp-security-labs public advisory inventory",
        "Accept-Encoding": "gzip",
        "Accept": "application/json",
    }
    if payload is not None:
        headers["Content-Type"] = "application/json"
    if urllib.parse.urlparse(url).hostname == "api.github.com":
        headers["Accept"] = "application/vnd.github+json"
        headers["X-GitHub-Api-Version"] = "2022-11-28"
    request = urllib.request.Request(
        url,
        headers=headers,
        data=None if payload is None else json.dumps(payload).encode(),
    )
    evidence = {
        "url": url,
        "requested_at_utc": datetime.now(timezone.utc).isoformat(timespec="seconds"),
    }
    if payload is not None:
        evidence["payload"] = payload
    try:
        with urllib.request.urlopen(request, timeout=18) as response:
            data = response.read()
            if response.headers.get("Content-Encoding") == "gzip":
                data = gzip.decompress(data)
            evidence["status"] = response.status
            evidence["sha256_uncompressed_body"] = hashlib.sha256(data).hexdigest()
            if response.headers.get("Link"):
                evidence["pagination"] = response.headers["Link"]
            return evidence, json.loads(data)
    except urllib.error.HTTPError as error:
        evidence["status"] = error.code
        evidence["error"] = error.reason
    except (OSError, ValueError) as error:
        evidence["error"] = str(error)
    return evidence, None


def select(item, *fields):
    return {field: item[field] for field in fields if field in item}


def github_advisories(kind, exact_versions=False):
    affects = [f"{name}@{version}" for name, version in PACKAGES.items()] if exact_versions else PACKAGES
    package_names = {name.lower() for name in PACKAGES}
    evidence, result = fetch(
        "https://api.github.com/advisories",
        {"ecosystem": "nuget", "type": kind, "affects": ",".join(affects), "per_page": 100},
    )
    if result is not None:
        evidence["records"] = [
            {
                **select(item, "ghsa_id", "cve_id", "summary", "severity", "html_url",
                         "published_at", "withdrawn_at"),
                "vulnerabilities": [
                    affected for affected in item["vulnerabilities"]
                    if affected["package"]["name"].lower() in package_names
                ],
            }
            for item in result
        ]
    return evidence


def github_issues(repository, search):
    evidence, result = fetch(
        "https://api.github.com/search/issues",
        {"q": f"repo:{repository} {search}", "per_page": 100, "sort": "created"},
    )
    if result is not None:
        evidence.update(select(result, "total_count", "incomplete_results"))
        evidence["records"] = [
            select(item, "number", "title", "state", "created_at", "closed_at", "html_url", "pull_request")
            for item in result["items"]
        ]
    return evidence


def osv_query(package=None, version=None):
    payload = {"commit": COMMIT}
    if package:
        payload = {"package": {"name": package, "ecosystem": "NuGet"}, "version": version or PACKAGES[package]}
    evidence, result = fetch("https://api.osv.dev/v1/query", payload=payload)
    if result is not None:
        evidence["records"] = [
            select(item, "id", "summary", "aliases", "published", "modified", "withdrawn")
            for item in result.get("vulns", [])
        ]
        evidence.update(select(result, "next_page_token"))
    return evidence


def nuget_feed():
    url = "https://api.nuget.org/v3/vulnerabilities/index.json"
    evidence, index = fetch(url)
    if index is None:
        return evidence
    evidence["pages"] = []
    for metadata in index:
        page_evidence, page = fetch(metadata["@id"])
        page_evidence["metadata"] = metadata
        if page is not None:
            if page == []:
                page = {}
            page_evidence["package_count"] = len(page)
            page_evidence["records"] = {
                name: page.get(name.lower(), []) for name in PACKAGES
            }
        evidence["pages"].append(page_evidence)
    return evidence


def nvd_search(keyword):
    evidence, result = fetch(
        "https://services.nvd.nist.gov/rest/json/cves/2.0",
        {"keywordSearch": keyword, "keywordExactMatch": "", "resultsPerPage": 100},
    )
    if result is not None:
        evidence.update(select(result, "totalResults", "resultsPerPage", "startIndex", "timestamp"))
        evidence["records"] = [
            select(item["cve"], "id", "published", "lastModified", "vulnStatus")
            for item in result["vulnerabilities"]
        ]
    return evidence


def cve_products(vulnerability):
    evidence, result = fetch(f"https://cveawg.mitre.org/api/cve/{vulnerability}")
    if result is not None:
        evidence.update(select(result["cveMetadata"], "cveId", "state", "datePublished", "assignerShortName"))
        cna = result["containers"]["cna"]
        evidence["affected"] = [
            select(item, "vendor", "product", "packageName", "repo", "versions")
            for item in cna.get("affected", [])
        ]
    return evidence


def dotnet_releases():
    evidence, result = fetch("https://builds.dotnet.microsoft.com/dotnet/release-metadata/10.0/releases.json")
    if result is not None:
        evidence.update(select(result, "latest-release", "latest-release-date", "latest-sdk",
                               "latest-runtime", "eol-date", "support-phase"))
        evidence["releases"] = [
            select(item, "release-date", "release-version", "security", "cve-list", "release-notes")
            for item in result["releases"]
            if "-" not in item["release-version"]
            and tuple(map(int, item["release-version"].split("."))) >= (10, 0, 8)
        ]
    return evidence


def write_artifacts():
    folder = ROOT / "artifacts" / "advisories"
    folder.mkdir(parents=True, exist_ok=True)
    tasks = {
        "nuget": (nuget_feed,),
        "dotnet-10": (dotnet_releases,),
        "osv-git-commit": (osv_query,),
        "osv-pipelines-positive-control": (osv_query, "System.IO.Pipelines", "4.5.0"),
        "github-reviewed": (github_advisories, "reviewed"),
        "github-reviewed-exact-versions": (github_advisories, "reviewed", True),
        "github-unreviewed": (github_advisories, "unreviewed"),
        "github-malware": (github_advisories, "malware"),
        "github-nager-activity": (github_issues, "nager/Nager.SmtpServerCore", ""),
        "github-original-issues": (
            github_issues, "cosullivan/SmtpServer", "in:title security OR vulnerability OR STARTTLS OR limit",
        ),
    }
    for package in PACKAGES:
        tasks[f"osv-{package.lower()}"] = (osv_query, package)
    for name in ("Nager.SmtpServerCore", "cosullivan/SmtpServer", "SmtpServer", "System.IO.Pipelines"):
        tasks[f"nvd-{name.replace('/', '-').lower()}"] = (nvd_search, name)
    for vulnerability in (
        "CVE-2019-8318", "CVE-2022-26990", "CVE-2023-2383", "CVE-2023-2386", "CVE-2023-2388",
        "CVE-2023-2389", "CVE-2023-44427", "CVE-2019-25383", "CVE-2018-8409", "CVE-2026-50659",
    ):
        tasks[vulnerability.lower()] = (cve_products, vulnerability)
    with ThreadPoolExecutor(max_workers=4) as executor:
        results = {
            executor.submit(function, *args): name
            for name, (function, *args) in tasks.items()
        }
        for result in as_completed(results):
            name = results[result]
            path = folder / f"{name}.json"
            evidence = result.result()
            path.write_text(json.dumps(evidence, indent=2) + "\n", encoding="utf-8")
            print(f"{path.relative_to(ROOT)}  HTTP {evidence.get('status', 'failed')}", flush=True)


if __name__ == "__main__":
    write_artifacts()
