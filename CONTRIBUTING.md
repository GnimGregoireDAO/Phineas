# Contributing Guide

This document defines the conventions our team follows throughout this project.
Please read at least Branch naming convention, Commit message, Issue workflow before opening your first branch or issue.

## Table of Contents

- [Branch Naming Convention](#branch-naming-convention)
- [Commit Message Convention](#commit-message-convention)
- [Labels](#labels)
- [Issue Workflow](#issue-workflow)
- [Git Workflow Strategy](#git-workflow-strategy)
- [Merge Request Process](#merge-request-process)
- [Code Review Checklist](#code-review-checklist)
- [Testing Requirements](#testing-requirements)
- [Definition of Done](#definition-of-done)
- [Coding Standards](#coding-standards)
- [Development Setup](#development-kxzsetup)

---

## Branch Naming Convention

Format: `<type>/<short-description>`

Examples:

- `feature/user-authentication`
- `fix/login-validation-error`
- `chore/setup-ci-pipeline`
- `docs/update-readme`
- `refactor/user-service-optimization`

Types: `feature`, `fix`, `chore`, `docs`, `refactor`

Best practices:

- Use hyphens to separate words (kebab-case)
- Keep descriptions short and meaningful (max 50 chars)
- Reference issue number when applicable: `feature/user-auth-#42`

---

## Commit Message Convention

We follow Conventional Commits:

```
<type>: <short description>

[optional body]

[optional footer]
Closes #<issue-number>
```

Examples:

- `feat: add user login endpoint`
- `fix: correct password hashing bug in authentication service`
- `docs: update API documentation for auth endpoints`
- `chore: configure SAST analysis in CI pipeline`
- `test: add unit tests for UserService class`
- `refactor: extract validation logic into separate module`

Types: `feat`, `fix`, `docs`, `style`, `refactor`, `test`, `chore`

Guidelines:

- Use imperative mood ("add" not "added" or "adds")
- Don't capitalize first letter
- No period at the end
- Body should explain what and why, not how
- Reference issue in footer: `Closes #12`

---

## Labels

| Category | Labels | Purpose |
|---|---|---|
| Type | `type::feature`, `type::bug`, `type::docs`, `type::analysis`, `type::design`, `type::chore` | Nature of the task |
| Priority | `priority::must`, `priority::should`, `priority::could`, `priority::wont` | MoSCoW priority (must have → won't have) |
| Status | `status::todo`, `status::in-progress`, `status::in-review`, `status::blocked`, `status::done` | Current state in workflow |
| Component | `component::frontend`, `component::backend`, `component::database`, `component::auth`, `component::api` | Affected part of the system |


Label assignment:

- Type and Priority are mandatory when creating an issue
- Component depends on the work scope
- Status is updated as work progresses

---

## Issue Workflow

1. All work starts as an issue — no untracked branches or commits
2. Assign labels:
   - Type label (feature, bug, docs, chore, analysis, design)
   - Priority label (must, should, could, won't)
   - Component label (frontend, backend, database, auth, api)
3. Assign to milestone (sprint) and yourself
4. Move across board: `todo → in-progress → in-review → blocked (if needed) → done`
5. Reference in commits: `Closes #12`, `Refs #45`

Issue title format:

- Be descriptive: "Add JWT authentication to login endpoint" ✅
- Avoid vague titles: "Fix login" ❌

---

## Git Workflow Strategy

We use a GitLab flow: `main` is the default branch, `dev` is the integration
branch, and work happens on feature branches:

### Branch flow

```
main (default branch, production-ready)
  ↑
dev (integration branch)
  ↑
feature/fix/chore/docs branch
  ↓
Merge Request (requires review + green pipeline)
  ↓
Merge into dev, then dev into main
```

### Key rules

- Create branch from `main` (always latest stable)
- Make atomic commits — one logical change per commit
- Push regularly to avoid long-lived branches (max 1 week)
- Open a PR as soon as possible — don't wait until fully done
- Never force push to `main` or shared branches
- Delete branch after merge (auto-delete enabled)

---

## Merge Request Process

### Requirements before merge

- Minimum approvals: 1
- Reviewers assigned: the one who is available
- MR title follows convention: `feat: description` (same as commits)
- Linked to issue: `Closes #X` in MR description
- Pipeline verte : build, lint, tests et analyses de sécurité (SAST, secrets)
- No merge conflicts
- Branch deleted after merge

### MR Description Template

```markdown
## Issue
Closes #<issue-number>

## Description
Brief description of changes and why they were made.

## Type of Change
- [ ] New feature
- [ ] Bug fix
- [ ] Documentation update
- [ ] Refactoring
- [ ] Performance improvement

## Screenshots (if UI changes)
[Add screenshots for frontend changes]

## Checklist
- [ ] My code follows the coding standards
- [ ] I have added/updated tests
- [ ] All tests pass locally
- [ ] SAST and secret-detection jobs pass
- [ ] Documentation is updated (optional)
- [ ] No breaking changes introduced
```

### Approval Process

- Any team member can review
- At least 1 reviewer should be familiar with the component
---

## Code Review Checklist

Reviewers must verify:

**Correctness**

- [ ] Code solves the stated problem
- [ ] No logical errors or edge cases missed
- [ ] Error handling is appropriate

**Code Quality**

- [ ] Naming conventions followed (PascalCase/camelCase as applicable)
- [ ] No dead code, unused imports, or console.log
- [ ] Functions are single-responsibility
- [ ] Comments explain "why", not "what"

**Tests**

- [ ] Tests are included (if not, ask why)
- [ ] Tests cover normal and edge cases
- [ ] Tests are meaningful (not just achieving coverage %)
- [ ] Coverage maintained ≥ 70%

**Security & Secrets**

- [ ] No hardcoded API keys, passwords, tokens
- [ ] No sensitive data in comments or logs
- [ ] Proper input validation
- [ ] SQL injection protection (parameterized queries)
- [ ] CORS and authentication properly configured

**Performance**

- [ ] No unnecessary loops or nested calls
- [ ] Async/await used appropriately
- [ ] Large lists/objects handled efficiently

**Documentation**

- [ ] Code comments explain complex logic
- [ ] API docs updated (if endpoint changes)
- [ ] README updated (if setup/config changes)
- [ ] Breaking changes documented

### Comment style

- Be constructive and respectful
- Ask questions instead of demanding: "Could we extract this into a helper function?" ✅
- Praise good practices: "Nice use of dependency injection here" 👍
- Mark as "Request changes" only for blocking issues (logic errors, security)
- Mark as "Comment" for suggestions and nitpicks

---

## Testing Requirements

### Backend (C# / ASP.NET Core)

Framework: xUnit

Minimum coverage: 70% (target, not yet enforced by CI)

Test structure:

```
Tests/
  ├── Unit/
  │   ├── Services/
  │   ├── Controllers/
  │   └── Models/
  ├── Integration/
  └── Fixtures/
```

Running tests:

```bash
# Run all tests
dotnet test

# Tests that need PostgreSQL (unit tests run without any setup)
PHINEAS_TEST_CONNECTION="Host=localhost;Port=54322;Database=postgres;Username=postgres;Password=postgres;SSL Mode=Disable" dotnet test

# Line coverage (Cobertura) + Application/Domain summary used by CI
dotnet test --collect:"XPlat Code Coverage" --results-directory TestResults
python3 scripts/coverage_summary.py TestResults Phineas.Application Phineas.Domain

# Run specific test class
dotnet test --filter ClassName=UserServiceTests

# Watch mode (if available)
dotnet watch test
```

Test naming convention:

```csharp
[Fact]
public void MethodName_GivenCondition_ExpectedResult()
{
    // Arrange
    var user = new User { Id = 1, Email = "test@example.com" };

    // Act
    var result = userService.GetUser(1);

    // Assert
    Assert.NotNull(result);
    Assert.Equal(user.Email, result.Email);
}
```

Requirements:

- All public methods must have tests
- Edge cases and error scenarios covered
- Use mocking for external dependencies (mocks, stubs)
- Async methods tested with proper async/await

### Frontend (React / TypeScript)

Framework: Vitest + React Testing Library

Minimum coverage: 70% (target, not yet enforced by CI)

Test structure:

```
src/
  ├── components/
  │   ├── UserCard.tsx
  │   └── UserCard.test.tsx
  ├── hooks/
  │   ├── useUserData.ts
  │   └── useUserData.test.ts
  ├── services/
  └── __tests__/
      └── integration/
```

Running tests:

```bash
# Run all tests
npm test

# Run with coverage
npm test -- --coverage

# Run in watch mode
npm test -- --watch

# Run specific test file
npm test -- UserCard.test
```

Test naming convention:

```typescript
describe("UserCard Component", () => {
  it("should render user name when data is provided", () => {
    render(<UserCard user={{ id: 1, name: "John" }} />);
    expect(screen.getByText("John")).toBeInTheDocument();
  });

  it("should show loading state while fetching", () => {
    render(<UserCard loading={true} />);
    expect(screen.getByRole("progressbar")).toBeInTheDocument();
  });
});
```

Requirements:

- All components have tests
- User interactions tested (click, input, navigation)
- Edge cases and error states covered
- Mocked API calls and external dependencies

### CI/CD Integration

Both frontend and backend must:

- Pass all tests in CI before merge ✅
- Target at least 70% coverage
- Pass the GitLab security jobs (SAST, secret detection)
- Pass linting/formatting checks

Tests that fail in CI block merge.

---

## Definition of Done

A task/story is considered Done when ALL the following are met:

- [ ] Code implemented and merged into `main`
- [ ] Tests written and passing (70%+ coverage)
- [ ] Code reviewed and approved by 1 team member
- [ ] CI/CD pipeline passes (build, lint, tests, security)
- [ ] SAST and secret-detection jobs pass
- [ ] No known bugs remain (verified by tester/reviewer)
- [ ] Documentation updated:
  - [ ] Code comments added (if complex)
  - [ ] API docs updated (if endpoint changed)
  - [ ] README/wiki updated (if setup changed)
- [ ] Performance acceptable:
  - [ ] Load times reasonable
  - [ ] Memory usage acceptable
- [ ] Security verified (no secrets, proper auth/validation)
- [ ] Deployed to staging (if applicable for your workflow)

**Definition of Done Review:** Before marking as "done", run through this checklist.

---

## Coding Standards

### C# / ASP.NET Core

**Naming Conventions**

```csharp
// Classes, Methods, Properties: PascalCase
public class UserService { }
public void GetUserById() { }
public string FullName { get; set; }

// Variables, Parameters: camelCase
var userName = "Alice";
public void ProcessUser(string userName) { }

// Constants: UPPER_SNAKE_CASE
private const int MAX_RETRIES = 3;
public const string DEFAULT_LANGUAGE = "en-US";

// Interfaces: IPascalCase
public interface IUserRepository { }

// Private fields: _camelCase
private string _internalState;
private readonly ILogger _logger;
```

**Project Structure**

```
src/
  ├── Controllers/           # API endpoints
  ├── Services/              # Business logic
  ├── Models/                # Domain entities
  ├── DTOs/                  # Data Transfer Objects
  ├── Repositories/          # Data access layer
  ├── Middleware/            # Custom middlewares
  ├── Validators/            # Validation logic
  ├── Extensions/            # Extension methods
  └── Exceptions/            # Custom exceptions

Tests/
  ├── Unit/
  ├── Integration/
  └── Fixtures/
```

**Code Style & Formatting**

```csharp
// Indentation: 4 spaces (use .editorconfig)
public class User
{
    public int Id { get; set; }
    public string Name { get; set; }
}

// Line length: max 120 characters
// Use var for obvious types
var user = new User { Id = 1, Name = "Alice" };

// Don't use var for non-obvious types
User? userFromDb = await _repository.GetUserAsync(id);
```

**Async/Await**

```csharp
// Always use async/await, suffix method names with Async
public async Task<User> GetUserAsync(int id)
{
    return await _repository.GetUserAsync(id);
}

// Never use .Result or .Wait() (causes deadlocks)
var user = GetUserAsync(1).Result;  // ❌ Bad
var user = await GetUserAsync(1);   // ✅ Good
```

**Null Safety (C# 8+)**

Enable in `.csproj`:

```xml
<PropertyGroup>
  <Nullable>enable</Nullable>
</PropertyGroup>
```

Usage:

```csharp
// Non-nullable by default
public string Name { get; set; }  // Cannot be null

// Nullable when needed
public string? MiddleName { get; set; }  // Can be null

// Null checks
if (user.MiddleName is not null)
{
    Console.WriteLine(user.MiddleName.Length);
}

// Null-coalescing operator
public string DisplayName => user.MiddleName ?? "No middle name";

// Null-forgiving operator (use sparingly!)
var length = user.Name!.Length;  // Only if you're certain
```

**Error Handling**

```csharp
// Throw meaningful exceptions
if (user is null)
{
    throw new ArgumentNullException(nameof(user));
}

if (id <= 0)
{
    throw new ArgumentException("User ID must be positive", nameof(id));
}

// Log exceptions
try
{
    await ProcessUserAsync(user);
}
catch (Exception ex)
{
    _logger.LogError(ex, "Failed to process user {UserId}", user.Id);
    throw;
}
```

**Comments & Documentation**

```csharp
// ✅ Good: explains why
// We cache user by ID because lookups are frequently repeated
var cachedUser = _cache.Get<User>(userId);

// ❌ Bad: explains what (code is self-explanatory)
// Get user by ID
var user = await _repository.GetUserAsync(userId);

/// <summary>
/// Retrieves a user by their ID from the database.
/// </summary>
/// <param name="id">The unique identifier of the user.</param>
/// <returns>The user if found; otherwise, null.</returns>
public async Task<User?> GetUserAsync(int id)
{
    // Implementation
}
```

### React / TypeScript

**Naming Conventions**

```typescript
// Components: PascalCase (file: UserCard.tsx)
export const UserCard: React.FC<UserCardProps> = ({ user }) => (
  <div>{user.name}</div>
);

// Custom hooks: camelCase with "use" prefix
export const useUserData = (userId: number) => {
  const [user, setUser] = useState(null);
  // Implementation
  return user;
};

// Variables, functions: camelCase
const userName = "Alice";
const formatUserName = (name: string) => name.toUpperCase();

// Constants: UPPER_SNAKE_CASE
const MAX_USER_NAME_LENGTH = 50;
const API_TIMEOUT_MS = 5000;

// Interfaces/Types: PascalCase
interface UserCardProps {
  user: User;
  onDelete?: () => void;
}

type UserRole = "admin" | "user" | "guest";
```

**Project Structure**

```
src/
  ├── components/            # Reusable UI components
  │   ├── UserCard/
  │   │   ├── UserCard.tsx
  │   │   ├── UserCard.test.tsx
  │   │   └── UserCard.module.css
  │   └── Button/
  ├── pages/                 # Page components (routes)
  ├── hooks/                 # Custom React hooks
  ├── services/              # API calls, utilities
  ├── types/                 # TypeScript interfaces/types
  ├── utils/                 # Helper functions
  ├── styles/                # Global CSS/Tailwind
  └── __tests__/             # Integration tests
```

**Code Style & Formatting**

```typescript
// Use Prettier for formatting (2 spaces)
// Use ESLint (airbnb config + react rules)

// Component structure
export const UserCard: React.FC<UserCardProps> = ({ user, onDelete }) => {
  const [isLoading, setIsLoading] = useState(false);

  const handleDelete = async () => {
    setIsLoading(true);
    try {
      await deleteUser(user.id);
    } catch (error) {
      console.error("Failed to delete user:", error);
    } finally {
      setIsLoading(false);
    }
  };

  return (
    <div className="card">
      <h3>{user.name}</h3>
      <button onClick={handleDelete} disabled={isLoading}>
        Delete
      </button>
    </div>
  );
};
```

**Imports**

```typescript
// Absolute imports for services/types (configure in tsconfig.json)
import { useUserData } from "@/hooks/useUserData";
import type { User } from "@/types/user";
import { api } from "@/services/api";

// Relative imports within component folders
import { Header } from "./Header";
import styles from "./UserCard.module.css";
```

**Type Safety**

```typescript
// Always type function parameters and return values
function fetchUser(userId: number): Promise<User> {
  return api.get<User>(`/users/${userId}`);
}

// Use interfaces for component props
interface UserListProps {
  users: User[];
  onUserSelect: (user: User) => void;
  loading?: boolean;
}

// Avoid any; use unknown if needed
function process(data: unknown): void {
  if (typeof data === "string") {
    console.log(data.toUpperCase());
  }
}
```

**Comments & Documentation**

```typescript
// ✅ Good: explains why
// Memoize to prevent re-renders when parent updates but users array unchanged
const UserList = React.memo(({ users }: { users: User[] }) => (
  <div>{users.map(user => <UserCard key={user.id} user={user} />)}</div>
));

// ❌ Bad: states the obvious
// Loop through users
users.forEach(user => console.log(user.name));

/**
 * Formats a user's full name with proper capitalization.
 * @param firstName - The user's first name
 * @param lastName - The user's last name
 * @returns The formatted full name
 */
export const formatUserName = (firstName: string, lastName: string): string => {
  return `${firstName.charAt(0).toUpperCase()}${firstName.slice(1)} ${lastName}`;
};
```

### Linting & Formatting Tools

Backend:

```bash
# StyleCop Analyzers (C# linting)
dotnet add package StyleCop.Analyzers

# EditorConfig for consistent formatting
# Use .editorconfig at project root
```

Frontend:

```bash
# ESLint (linting)
npm install --save-dev eslint eslint-config-airbnb eslint-plugin-react

# Prettier (code formatting)
npm install --save-dev prettier

# Pre-commit hooks
npm install --save-dev husky lint-staged
npx husky install
```

---

## Development Setup

### Required Tools

- Git 2.30+
- .NET SDK 10.0+
- Node.js 20.19+ or 22.12+
- npm 9+
- Visual Studio Code (C# and React extensions) OR JetBrains Rider
- Docker + Docker Compose for the local database
- Supabase CLI (`supabase start`)
- glab (GitLab CLI, optional but recommended)

### Recommended Tools

- EditorConfig plugin (VS Code / Rider)
- oxlint + Prettier plugins


### Installation

**1. Clone the repository**

```bash
git clone git@git.dti.crosemont.quebec:2234758/Phineas.git
cd Phineas
```

**2. Backend setup**

```bash
cd backend
dotnet restore
dotnet build
dotnet test
```

**3. Frontend setup**

```bash
cd frontend
npm install
npm run lint
npm test
```

**4. Database setup **

```bash
# from the repository root: local PostgreSQL via Supabase
supabase start
```

`Phineas.Api/appsettings.Development.json` (committed, development only)
points at that database on `localhost:54322`.

**5. Environment variables**

```bash
# Backend: appsettings.Development.json is committed for local development
# (connection string, Clerk issuer, CORS). Never put production secrets there.

# Frontend
cp frontend/.env.example frontend/.env.local
# then set VITE_CLERK_PUBLISHABLE_KEY
```

**6. Run development servers**

```bash
# Terminal 1: Backend API
cd backend
dotnet watch run

# Terminal 2: Frontend (new terminal)
cd frontend
npm run dev
```

**7. Verify everything works**

- Backend API: http://localhost:5131
- Frontend: http://localhost:5173
- Backend tests: `dotnet test`
- Frontend tests: `npm test`

### IDE Configuration

**Visual Studio Code:**

- Install C# extension (`ms-dotnettools.csharp`)
- Install ES7+ React/Redux/React-Native snippets
- Install ESLint extension
- Install Prettier extension
- Install EditorConfig extension
- Install GitLab Workflow extension (optional)

**JetBrains Rider:**

- Built-in support for C#, TypeScript, React
- Enable EditorConfig in Settings → Code Style
- Configure ESLint in Settings → Languages & Frameworks → JavaScript → ESLint

### Pre-commit Hooks

Setup Husky (frontend):

```bash
cd frontend
npx husky install
npx husky add .husky/pre-commit "npm run lint-staged"
```

`.lintstagedrc.json`:

```json
{
  "*.{ts,tsx,js}": "eslint --fix",
  "*.{ts,tsx,js,json,md}": "prettier --write"
}
```

### First PR Checklist

Before opening your first PR, verify:

- [ ] Created branch from `main`
- [ ] Committed with conventional message format
- [ ] All tests pass locally
- [ ] No linting errors: `npm run lint` and `dotnet build`
- [ ] Coverage maintained: `npm test -- --coverage` or `dotnet test /p:CollectCoverage=true`
- [ ] Opened PR with proper description and linked issue

### CI/CD Pipeline

Our CI/CD pipeline automatically validates all PRs:

1. **Build** — Compile code (backend & frontend)
2. **Lint** — oxlint (frontend), dotnet format (backend)
3. **Test** — Run all unit and integration tests
4. **Security** — SAST and secret detection (GitLab security templates)
5. **Docker** — Build and push the API image on `main` and tags

All checks must pass before merge is allowed.

### Security

- Never commit secrets (API keys, tokens, passwords)
- Use `.env` files for local development (add to `.gitignore`)
- Always validate user input server-side
- Use parameterized queries to prevent SQL injection
- Enable HTTPS in production
- Keep dependencies updated: `dotnet outdated` and `npm audit`

---

*This document is a living reference — update it as the team agrees on new conventions. Last updated: 2026-09-25*
## Backend architecture

Backend code follows the [Backend Clean Architecture Playbook](docs/architecture/backend-playbook.md).

## Running backend tests

Unit tests run without any setup:

```powershell
dotnet test backend/Phineas.slnx
```

PostgreSQL tests need a database. With Docker Desktop running and local Supabase started (`npx supabase start`):

```powershell
$env:PHINEAS_TEST_CONNECTION = "Host=localhost;Port=54322;Database=postgres;Username=postgres;Password=postgres"
dotnet test backend/Phineas.slnx
```

Each run of the shared fixture creates a temporary `phineas_test_<guid>` database, applies the migrations, and drops it afterwards.
