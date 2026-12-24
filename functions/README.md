# StepVerse Firebase functions

The ranking trigger reads the saved journey, verifies that the handle belongs to the save owner,
excludes simulated steps, and enforces daily limits before publishing rankings.

This validates what the game reports and centralizes ranking writes. It cannot attest that a
person physically walked the steps a phone reported.

Deploy the functions to `stepverse-50cb4` and verify a cloud save publishes a ranking before
publishing the companion database rules, which disable direct client ranking writes.

The account deletion function requires a recently authenticated linked account. It removes
the Next Stop cloud save, owned handle, and tracked ranking entries before deleting Firebase
Authentication. Publish the companion rules so old clients cannot write after deletion starts.
Verify with a disposable account before enabling the feature in a released app.
