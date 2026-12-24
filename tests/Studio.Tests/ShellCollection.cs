using Xunit;

namespace Studio.Core.Tests;

/// <summary>These tests take over the console of the whole process to read what the command says. While they run nobody else can write in it:
/// a line of another test, printed at the same time, would be read as an answer.</summary>
[CollectionDefinition("Shell", DisableParallelization = true)]
public sealed class ShellCollection;
