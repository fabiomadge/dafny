---
title: Can datatypes extend traits?
---

## Question

I heard a rumor of datatypes extending traits coming in the pipeline. How will that work? Will we be able to use `is` and `as` with such types?

## Answer

Yes, a datatype can extend a trait, as in `datatype D extends MyTrait = A | B`, unless the trait is a reference type,
that is, unless it or a trait it extends is declared with `extends object`.

The traits need to be declared when the datatype is declared; the trait cannot be added later on.

`is` and `as` are possible.
