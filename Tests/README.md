# Headless verification

`CoreTests.cs` exercises GambitCore rules. `UnityStubs.cs` provides
minimal UnityEngine API stubs so GambitGame.cs also compiles
headlessly. Stubs are verification only and are not part of the
Unity project (outside Assets/). Result Dec 20, 2026: compile
clean under .NET 8.0.428, 18 passed, 0 failed.
