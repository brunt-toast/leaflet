# Agents

This document specifies rules and guidelines for AI agents. Agents should keep this document in mind while making any edits.

## General Principles

Follow YAGNI principles and make the smallest, most elegant solution possible.

When creating and/or modifying files, check the current file and other files with similar purpose to make sure you're up to date and compliant with established conventions and standards that may not be documented elsewhere in the repository. These conventions include, but are not limited to: Naming conventions, life cycle trends, logging patterns, and localisation.

If you're noticing that your shell isn't working as expected or programs you expect to be present are missing, check which operating system and shell you are using. You may have made an incorrect assumption about that.

Focus on the problem at hand. Don't get distracted by cleaning up code that isn't relevant to what we're doing right now.

Treat compiler warnings as generally unacceptable. If you have introduced a new compiler warning, consider patching the cause. If there is a compelling reason for its existence, suppress it with \#pragma and include a comment on why is is acceptable.

## Coding Conventions

Our coding conventions are largely inspired by those of the .NET Runtime team. The points listed below are either deviations from that standard, or notable points that should be considered more thoroughly.

### Symbol Naming

We use British English to name symbols, except where external APIs establish another convention.

We avoid abbreviations, except those established by .NET standard libraries and Dynamics 365. This reduces friction during onboarding.

We name static fields in `s_camelCase`. This makes code more readable.

### General styles

Unless specifically exempted, we use the latest C# features.

We use Allman-style braces, even in scenarios where braces could be omitted, e.g. single-line "if" statement bodies. This makes code more readable and easier to merge.

We permit the use of `var` if and only if the expression is assigning a literal or `new` expression. This helps people reading the code understand typing without IDE tools.

When using `using var x = new()`, we use assignment instead of initialization to make cleanup better in the case of an exception.

We prefer to use code-behind/css-behind/js-behind over @{}/&lt;style&gt;/&lt;script&gt; in Razor projects.

When using ternary statements, we put new lines and four spaces of indentation before `?` and `:`.

We place classes and interfaces in dedicated files, except where an interface has only one implementation, in which case it may be placed below its implementation.

We give classes a single purpose. Methods that deviate significantly from the purpose of a class should be extracted into a dedicated class.

### Anti-patterns

We prefer to keep comments and docstrings to an absolute minimum. This is based on the principle that good code is self-documenting, and confusing code should be refactored to be self-explanatory rather than explained with a comment that will eventually become stale. Comments are acceptable to explain counter-intuitive behaviours of dependencies we do not own, and to explicitly specify `// ignored` in an empty catch block.

We avoid `unsafe` and `goto` where possible, because they create code that is difficult to understand and prone to bugs.

We never use primary constructors, because doing so takes away our ability to distinguish between references to the class and references to the constructor in the IDE, and because primary constructor paramter names make them indistinguishable from method parameters or local variables.

## Architecture and Design

### Folder Structure

We place all files and classes in a folder relevant to their purpose first and their functional area second. Example layout for a project:

```
src/
    MyProject/
        Components/
        Extensions/
        Ioc/
        Messages/
        Models/
        Properties/
        Resources/
        Services/
        ViewModels/
        Unions/
        Utils/
```

### IoC

We depend on inversion of control (IoC) using `Microsoft.Extensions.DependencyInjection`'s dependency injection (DI) container.

Generally, the service type should be an interface exposing the minimum functional requirements of the service, and the implementation type should be a concrete class implementation of the interface. This makes it easier for us to switch out the implementation later, even if there's only one implementation now.

Classes should request the services they depend on as constructor parameters. If a class needs to consider multiple possible implementation types for a service type, it may ask for `IEnumerable<TService>`. There is rarely a good reason for a service to depend on `IServiceProvider`.

Ideally, constructors should exist for the exclusive purpose of assigning dependencies to fields and properties. A constructor should never throw an exception or call a method that might heuristically result in an exception being thrown. Any required initialisation on dependencies should be done in `Init[For][Async]`.

Classes that depend on an instance that is known only at runtime should be resolved via DI and paired with their runtime dependency in `InitFor[Async]`, rather than depending on the runtime dependency in the constructor. For example, every instance of `MyViewModel` exists for a `MyModel`, so:

```cs
// BAD example - can't be resolved via DI
public class MyViewModel
{
    private readonly MyModel _model;

    public MyViewModel(IDependency1 dependency1, IDependency2 dependency2, MyModel model)
    {
        _model = model;
        // ...
    }
}

// GOOD example - resolves via DI
public class MyViewModel
{
    private MyModel? _model;

    public MyViewModel(IDependency1 dependency1, IDependency2 dependency2)
    {
        // ...
    }

    public void InitFor(MyModel model)
    {
        _model = model;
    }
}
```

If using the decorator pattern, we use the Scrutor library. Decorated services are registered as demonstrated below: the core service is registered normally, and decorators are added in order, with the outer layer appearing last.

```cs
sc.AddScoped<IMyService, CoreMyService>();
sc.Decorate<IMyService, CachingMyService>();
sc.Decorate<IMyService, LoggingMyService>();
```

Every service type that we own should be able to be resolved to an implementation type. Projects should contain a test to assert that every service type we register can be resolved, so we can protect against DI failures at test time.

## Dependencies and Tooling

We use Visual Studio (not Visual Studio Code) as our IDE.

We use Azure DevOps as our git platform and CI/CD platform. Do not write for GitHub.

Our preferred logging engine is Serilog, however you should also adapt the Microsoft.Extensions.Logging (MEL) `ILogger` interface such that if it is injected instead of `Serilog.ILogger`, it will route to the Serilog logger.

## Error Handling and Logging

We avoid allowing unhandled exceptions to terminate the program at all costs. There is rarely a case where we want the program to terminate immediately, rather than log an error or display a message to the user. Any likely exceptions should be logged and handled.

Usually, an `async void` method should be replaced with an `async Task`. Where `async void` is strictly necessary, we must catch and log all exceptions in the method body. It is unacceptable for any line, no matter how safe, to sit outside of the `try` block.

```cs
public class C
{
    private readonly ILogger _logger;

    public C(ILogger logger)
    {
        _logger = logger;
    }

    public async void DoThingAsync()
    {
        try
        {
            // ...
        }
        catch (Exception ex)
        {
            _logger.Error(ex, "Unexpected exception in async void");
        }
    }
}
```

## Testing

For new test projects, we use MSTest. One test project should test exactly one main project. The layout of a test project is described below. We always use the data source attribute pattern, rather than for-loops in test methods or dynamic data attributes on methods.

```
test/
    MyProject.Tests/
        DataSources/
            Options/
                OptionsDataSourceAttribute.cs
        Stubs/
            Services/
                StubMyService.cs
        Tests/
            Commands/
                MyCommand.cs
```

Test methods should be named in PascalCase 3 underscore-delimited sections: `[ServiceUnderTest]_Should[ExhibitBehaviour]_When[Condition]`. Note that `_WhenCondition` is optional for tests that do not have a condition.

The body of a test method should roughly follow 3 stages: "Assemble", where the scenario is set up; "Act", where the service under test is exercised, and "Assert", where assertions are made that will cause the test to fail if the behaviour was not as expected.

## Version Control

We use git for version control, hosted in Azure DevOps.

For branching, we use a simplified workflow inspired by gitflow. `dev` is considered to be a stable branch and should be deployable at any time. All new work should branch off from `dev`, and merged back into `dev` when done.

Branches may be named for the following conventions:

- `c/*/*` represents a customer, e.g. `c/ABC/*` is related to customer `ABC`.
- `f/*` represents a named feature. `j/*` is usually preferred over `f/*`.
- `j/*` represents a Jira ticket. `*` is to be substituted with the ticket number. Most feature and bugfix branches should be named this way.
- `u/*/*` belongs to a specific user, e.g. `u/jb/*` belongs to the user with the initials `jb`. It is expected that no other user interferes with such branches.
- `x/*` is for experiments.

Tags may be named for the following conventions:

- `ci/*` represents a CI pipeline run
- `v/*` (or `version/*`) represents a released version of the codebase

Hashes of refactor commits should be added on an individual line in `.git-blame-ignore-revs`.

## Agent Permissions

Agents should never run git commands without explicit instruction from the user.

## Things to Avoid

If a dialog is required and a UI library that offers dialogs is present, prefer to use the library's dialog implementation rather than rolling your own or requesting a dialog from the operating system.

Avoid premature optimisation. Code should be sensible, but readable first and performant second. Only start optimising for performance when we notice a real performance issue.

Don't introduce a `global.json` file. They cause friction by preventing users from building without installing and configuring the exact SDK version. If you require the functionality of a `global.json` file, place it under `sdk/{version}.json` and pass it to whichever command requires it using `--global-json-file`.
