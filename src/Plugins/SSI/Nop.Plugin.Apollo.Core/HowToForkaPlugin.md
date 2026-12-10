# How to Customise a Plugin for a Customer Project

This document outlines the workflow for third-party developers to customise a core plugin from the `SelectSystemsInternational` master library for a specific customer project (e.g., `staffclubsystem`).

## Context

Each plugin in the `SelectSystemsInternational` GitHub account is part of the master library of nopCommerce plugins. When a customer project requires customisation of a core plugin, we need a clean way to manage those changes without polluting the master library while still allowing future upstream updates.

## Workflow: Branching Strategy

Because third-party developers (such as the `staffclubsystem` account) have been granted **Write** access to the specific private plugin repositories they need, the recommended workflow is to use a dedicated feature branch within the master repository.

### 1. The Initial Setup

The system administrator will create a dedicated branch for the customer customisation directly on the source repository. 

For example, for the `Nop.Plugin.Apollo.Core` plugin:
- A branch named `feature/staffclub-customisation` has been created from `main`.

### 2. Developer Workflow

The third-party developer will clone the repository and switch to their dedicated branch:

```bash
# Clone the repository
git clone https://github.com/SelectSystemsInternational/Nop.Plugin.Apollo.Core.git

# Navigate into the directory
cd Nop.Plugin.Apollo.Core

# Fetch all branches and checkout the customisation branch
git fetch origin
git checkout feature/staffclub-customisation
```

The developer can now make their customisations, commit them, and push them back to this branch:

```bash
git add .
git commit -m "Implemented custom staff club features"
git push origin feature/staffclub-customisation
```

### 3. Submitting Changes via Pull Request

When the customisations are complete and ready to be integrated or reviewed:

1. Navigate to the repository on GitHub: https://github.com/SelectSystemsInternational/Nop.Plugin.Apollo.Core
2. Click the **Pull requests** tab.
3. Click **New pull request**.
4. Set the **base** branch to `main` (or another integration branch if specified).
5. Set the **compare** branch to `feature/staffclub-customisation`.
6. Review the changes, add a descriptive title and comments, and click **Create pull request**.

### Why Not Forking?

While forking is a common open-source workflow, GitHub's security model restricts automated systems and fine-grained access tokens from creating repositories (forks) in other user or organisation accounts. Since the third-party developer already has Write access as a collaborator on the private repository, the branch-based workflow provides the same isolation for development while remaining fully supported by the current access controls.

## Customer Project Integration

Once the customisation is complete, the plugin should be included in the Customer Project Hub (e.g., `StaffClubWebsiteSystem`) under the `/Plugins/` directory hierarchy, referencing the specific commit or branch containing the customisations.
