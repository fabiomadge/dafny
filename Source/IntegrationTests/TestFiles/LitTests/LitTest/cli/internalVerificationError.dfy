// An internal error during verification is reported, and the verifier exits with the code of a verification error.
// A prelude that also declares the type constructor of class C makes the Boogie program fail to resolve.
// RUN: %sed 's/^type Ty;/type Ty; function Tclass._module.C?(): Ty;/' "%binaryDir/DafnyPrelude.bpl" > "%t.bpl"
// RUN: %exits-with 4 %verify --prelude "%t.bpl" "%s" > "%t"
// RUN: %OutputCheck --file-to-check "%t" "%s"
// CHECK-L: internalVerificationError.dfy(12,7): Error: Internal error occurred during verification: Boogie program had 1 resolution errors:
// CHECK: more than one declaration of function name: Tclass\._module\.C\?$
// CHECK-L: Dafny program verifier finished with 0 verified, 0 errors

class C { }

method M() {
  assert 1 + 1 == 2;
}
