# `main` branch protection

GitHub branch protection is a remote repository setting; committing this file
does not enable it automatically. After the first push and one successful CI
run, configure a branch ruleset targeting `main` with these requirements:

- block branch deletion and force pushes;
- require changes through a pull request;
- require at least one approving review;
- dismiss stale approvals when new commits are pushed;
- require review from Code Owners;
- require all review conversations to be resolved;
- require the `test` status check from the `CI` workflow;
- require branches to be up to date before merging; and
- do not allow bypass except for repository recovery.

Verify the live setting in **Settings → Rules → Rulesets** (or **Branches** on
repositories using classic protection). The protection is complete only when a
direct push to `main` is rejected and a pull request cannot merge while `test`
is missing or failing.
