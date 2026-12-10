using Xunit;

namespace Slang.IDE.Core.Tests;

// Sessions and CacheLocation are process-wide statics: run these test classes one after the other.
[CollectionDefinition("Sessions", DisableParallelization = true)]
public class SessionsCollection { }
