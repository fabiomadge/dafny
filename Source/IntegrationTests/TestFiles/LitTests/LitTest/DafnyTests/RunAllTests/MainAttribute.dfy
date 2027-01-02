// The entry point of the translated program runs the tests, though Foo is marked {:main}.

// RUN: %translate cs %trargs --include-test-runner --no-verify --output "%t.cs" "%s"
// RUN: %OutputCheck --file-to-check "%t.cs" "%s"
// CHECK: .*WithHaltHandling\(\(\) => _module\.__default\.__Test____Main__\(.*

method {:main} Foo() {
}

method {:test} T() {
}
