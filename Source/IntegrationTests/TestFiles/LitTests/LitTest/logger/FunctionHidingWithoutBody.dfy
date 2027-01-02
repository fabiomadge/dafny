// RUN: %baredafny verify --use-basename-for-filename --show-snippets false --show-hints --suggest-proof-refactoring --type-system-refresh "%s" > "%t"
// RUN: %diff "%s.expect" "%t"

function Id(i: int): int { i }

// Functions are hidden in a body, so a lemma without one gets no suggestion to hide them.
lemma WithoutBody(i: int)
  requires i > 0
  requires 10 / i == Id(i)

lemma WithBody(i: int)
  requires i > 0
  requires 10 / i == Id(i)
{
}
