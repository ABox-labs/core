# The enter and leave hooks of SetEnterLeaveFunctionHooks3, for the System V x64 calling convention.
# The value that the mapper returned for the method is in R14 at enter, and in RDI at leave.
# dotnet/runtime: genProfilingEnterCallback and genProfilingLeaveCallback in src/coreclr/jit/codegenxarch.cpp.
# The runtime expects that a hook changes no register, so the stub saves each volatile register.
# If Active is 0, the stub returns immediately.
.intel_syntax noprefix
.macro STUB name, target, argument
    .globl \name
    .type \name, @function
    .p2align 4
\name:
    cmp     dword ptr [rip + Active], 0
    je      1f
    push    rax
    push    rcx
    push    rdx
    push    rsi
    push    rdi
    push    r8
    push    r9
    push    r10
    push    r11
    sub     rsp, 128
    movdqu  [rsp],     xmm0
    movdqu  [rsp+16],  xmm1
    movdqu  [rsp+32],  xmm2
    movdqu  [rsp+48],  xmm3
    movdqu  [rsp+64],  xmm4
    movdqu  [rsp+80],  xmm5
    movdqu  [rsp+96],  xmm6
    movdqu  [rsp+112], xmm7
    mov     rdi, \argument
    call    \target@PLT
    movdqu  xmm0, [rsp]
    movdqu  xmm1, [rsp+16]
    movdqu  xmm2, [rsp+32]
    movdqu  xmm3, [rsp+48]
    movdqu  xmm4, [rsp+64]
    movdqu  xmm5, [rsp+80]
    movdqu  xmm6, [rsp+96]
    movdqu  xmm7, [rsp+112]
    add     rsp, 128
    pop     r11
    pop     r10
    pop     r9
    pop     r8
    pop     rdi
    pop     rsi
    pop     rdx
    pop     rcx
    pop     rax
1:  ret
    .size \name, .-\name
.endm

.bss
.p2align 2
Active: .zero 4
.text
STUB EnterStub, EnterHook, r14
STUB LeaveStub, LeaveHook, rdi
.globl GetStubs
.type GetStubs, @function
GetStubs:
    lea     rax, [rip + EnterStub]
    mov     [rdi], rax
    lea     rax, [rip + LeaveStub]
    mov     [rsi], rax
    lea     rax, [rip + Active]
    mov     [rdx], rax
    ret
.size GetStubs, .-GetStubs
.section .note.GNU-stack, "", @progbits
