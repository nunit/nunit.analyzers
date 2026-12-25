# How to Contribute

There are several ways to contribute to this project. One can try things out, report bugs, propose improvements and new functionality, work on issues (for new contributors especially the issues marked with the labels **help wanted** and **Good First Issue**), and in general join in the conversations.

## Who can contribute

Anyone can contribute! And we really want new contributors, so join in!

We'd love to know who you are, so please indulge us by making your GitHub profile a little informative.

Many people have "funny" account names, which is absolutely fine. But if you do, please add a name that tells us a little more about you. It doesn't have to be your full name, just something that helps us know who we're talking to.

Next is your location or time zone. This helps us know when you're likely to be active, and often gives us a clue about which language you speak. All of this makes it easier for us to communicate with you.

Contributors come with very different backgrounds. Some have been on GitHub for years, while others are just getting started.

If you've been around for a while, your GitHub profile already tells us quite a lot. We'll often have a look and quickly get an idea of what kind of developer you are—frontend, backend, testing, QA, or perhaps even a CEO who's tired of CEO-ing and wants to do some real work between meetings!

If you're new to GitHub, we'd really appreciate a little more information, either in your profile or in your first comment. A short introduction goes a long way. If you're a student, tell us! If you're experimenting with open source or just looking for something interesting to work on, tell us that too. If you're an experienced developer but this is your first time on GitHub, we'd love to know. It helps us meet you where you are and provide the right kind of guidance.

Finally, if you work for a company—and especially if you're contributing because of your company's needs—it's useful to mention that in your profile or introduction as well.

A good profile helps build trust.

Here are a few examples of good GitHub profiles (including some of the NUnit maintainers). They're all different, but hopefully they give you the general idea.

- [Manfred](https://github.com/manfred-brands)
- [Terje](https://github.com/osiristerje)
- [Steven](https://github.com/stevenaw)

PS: *We will never discriminate against anyone based on who you are or why you want to contribute.*

## Use of AI and Prevention of AI Slop

AI is here to stay, and yes, we know you'll use it — we do too. The important part is **how** you use it. AI is a powerful tool when used wisely, and it can make you both more productive and a better contributor.

> [!IMPORTANT]
> We don't accept [AI Slop](https://arxiv.org/html/2603.27249v1): large amounts of AI-generated content that has not been properly reviewed, understood, or validated by the contributor.
>
> Contributions generated and submitted entirely by AI agents, without meaningful human review and ownership, are not accepted.
>
> We don't accept pull requests from accounts that run AI agents to send changes to many unrelated projects across GitHub, even when the AI use is disclosed. Every pull request takes maintainer time to review, check and approve. Such pull requests are closed, and the account may be blocked from the NUnit organization. This doesn't apply to contributors who use AI in their own work and review and own their changes as described above, also when that work spans several NUnit repositories.
>
> **You are responsible for everything you submit**, regardless of whether it was written by you or generated with the help of AI.  Please don't create unnecessary work for the maintainers by submitting content that hasn't been properly reviewed, understood, or tested.
>
> Repeated violations may result in you being blocked from contributing.

### These are easy wins

- Use AI to improve spelling, grammar, and sentence structure.
- Use AI to analyze existing code and explain how it works.
- Use AI to help you understand an issue or come up with a plan before you start coding.
- Use AI to review your own work before submitting it.

### But be more careful with coding and documentation

- Use AI to write code, but keep the context small and generate small, focused changes. **You** should know what you want to achieve and **you** should drive the AI—not the other way around.
- Use AI to write unit tests, but keep in mind that you must explicitly steer it to test the **problem**, not just verify the fix it suggested.
- Use AI to help write documentation, but always read it carefully yourself and verify that it is actually correct.
- Treat AI-generated code as a first draft. Review it just as carefully as you would review code from another contributor.
- Don't submit code that you can't explain, debug, or maintain yourself.
- Avoid large AI-generated rewrites or broad refactorings unless they've first been discussed with a maintainer.
- AI can confidently provide incorrect explanations. Always verify technical details before including them in code comments, documentation, issues, or pull requests.

### AI works best when you stay in control

The best AI-assisted contributions are usually those where the contributor already understands the problem and uses AI to speed up the work—not to replace their own thinking.

**Think of AI as an assistant, not as the contributor.** It can help you work faster, but it should never replace your understanding, judgment, or responsibility.

Small, well-understood, carefully reviewed contributions are almost always better than large AI-generated ones.

Remember that maintainer time is one of the project's most valuable resources. Please help us spend it improving NUnit rather than reviewing AI-generated mistakes.

### Further reading

- LLVM's excellent
  [AI Tool Use Policy](https://llvm.org/docs/AIToolPolicy.html),
  which follows many of the same principles as ours.


## Try Things Out

This project is still very much in its early stages, so the more eyes that take a look at the code, try out the analyzers on existing test etc. the better. So please try to use the analyzers with your NUnit test projects and provide feedback. The input is much appreciated.

## Report Bugs and Propose Improvements and New Functionality

The analyzers are still in its alpha release, so it is likely to contain a number of unknown bugs and/or missing some essential features. So try it out and provide feedback, such as bug reports or requests for improvements or new functionality.

### Bug Reports

For bug reports please provide as much information as possible:
* A short and clear title that describes the bug
* Version of the package
* Include steps to reproduce the issue
* The expected and the actual behaviour (preferably including small code examples)

### Requests for Improvements and New Functionality

For requests for improvements and new functionality please provide:
* A short and clear title that describes the feature
* A more thorough description of the feature (preferably including small code examples)
* Possibly how the feature relates to existing functionality

## Working on Issues

Please provide pull requests for issues, but before starting on a pull request comment in the issue such that we avoid duplicated work - also comment if you stop working on the issue. The issues marked with the labels **help wanted** and **Good First Issue** should be most accessible, and be a good starting ground for new contributors.

The coding standards is specified in the [.editorconfig](.editorconfig), and otherwise try to follow the existing codebase. Please also supply tests for changes - if the change is possible to test.

Note that by contributing to NUnit.Analyzers, you assert that:

* The contribution is your own original work.
* You have the right to assign the copyright for the work (it is not owned by your employer, or you have been given copyright assignment in writing).
* You [license](license.txt) the contribution under the terms applied to the rest of the NUnit.Analyzers project.
* You agree to follow the [code of conduct](CODE_OF_CONDUCT.md).

## Building the Project

First, make sure you have the right tools and templates on your machine. You'll need **Visual Studio 2019 version 16.3** (or newer) and the **.NET Compiler Platform SDK**. The **.NET Compiler Platform SDK** can be installed via the **Visual Studio Installer** under the **Individual components** tab and check the box for **.NET Compiler Platform SDK** (at the top of the **Compilers, build tools, and runtimes** section).

The project can now be built from within **Visual Studio**, or by using the **Cake** script in the root folder.

### Building using Visual Studio

From Visual Studio one can debug the analyzers by adding a small test that illustrates the problem (get inspiration from the existing tests - depending on whether it is a problem with a diagnostic or a codefix). Add a breakpoint to the relevant method, compile and run the test from within Visual Studio, and you can now debug the analyzer code.

### Building using Cake

The command `.\build.ps1` will restore the packages necessary to build the solution, build the projects, and then run the tests. The script can also build the projects in **Release** mode using the option `--configuration=Release` or create NuGet Packages using the option `--target=Pack`. This will create a NuGet package under `package\Debug\` (for a `Debug` build) and the file will be named `NUnit.Analyzers.***.nupkg` where `***` depends upon the build type (`Debug` vs. `Release`) and the version. The NuGet package can then be referenced from another project.
