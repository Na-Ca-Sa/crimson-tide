>AI tools were utilized during the development of this project.

## Contribution Workflow

### 1. Fork & Clone the Repository
1. Click the **Fork** button at the top right of this repository to create your own copy on GitHub.
2. Clone your forked repository to your local machine:
   ```bash
   git clone https://github.com/<your-username>/crimson-tide.git
   cd crimson-tide
   ```
3. Add the original repository as the `upstream` remote so you can stay up to date:
   ```bash
   git remote add upstream https://github.com/thuxgn/crimson-tide.git
   ```

---

### 2. Sync Fork & Pull Before Committing Any Code
> **Important:** Always sync your fork and pull the latest changes to your local machine **before** making or committing any changes. This prevents merge conflicts on shared files.

1. **Sync your fork on GitHub:**
   - Go to your forked repository page on GitHub.
   - Click **Sync fork** > **Update branch**.
2. **Pull the latest changes to your local machine:**
   ```bash
   git checkout main
   git pull origin main
   ```
   *(Alternatively, you can pull directly from upstream: `git pull upstream main`)*

---

### 3. Make Changes & Commit
1. Make your changes in the project.
2. Stage and commit your code with a clear commit message:
   ```bash
   git add .
   git commit -m "<description>"
   ```

---

### 4. Push & Create a Pull Request
1. Push your branch to your forked repository:
   ```bash
   git push origin main
   ```
2. Go to your forked repository on GitHub and click **Contribute** and **Open pull request**.
3. Add a clear title and description of what you changed, then click **Create pull request**.
