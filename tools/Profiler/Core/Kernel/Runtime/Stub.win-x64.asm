; The enter and leave hooks of SetEnterLeaveFunctionHooks3, for the Windows x64 calling convention.
; RCX has the value that the mapper returned for the method.
; The runtime expects that a hook changes no register, so the stub saves each volatile register.
; If Active is 0, the stub returns immediately.
EXTERN EnterHook:PROC
EXTERN LeaveHook:PROC
STUB MACRO name, target
name PROC
    cmp     Active, 0
    je      name&Off
    push    rax
    push    rcx
    push    rdx
    push    r8
    push    r9
    push    r10
    push    r11
    sub     rsp, 128
    movdqu  [rsp+32],  xmm0
    movdqu  [rsp+48],  xmm1
    movdqu  [rsp+64],  xmm2
    movdqu  [rsp+80],  xmm3
    movdqu  [rsp+96],  xmm4
    movdqu  [rsp+112], xmm5
    call    target
    movdqu  xmm0, [rsp+32]
    movdqu  xmm1, [rsp+48]
    movdqu  xmm2, [rsp+64]
    movdqu  xmm3, [rsp+80]
    movdqu  xmm4, [rsp+96]
    movdqu  xmm5, [rsp+112]
    add     rsp, 128
    pop     r11
    pop     r10
    pop     r9
    pop     r8
    pop     rdx
    pop     rcx
    pop     rax
name&Off:
    ret
name ENDP
ENDM
.data
Active DWORD 0
.code
STUB EnterStub, EnterHook
STUB LeaveStub, LeaveHook
; GetStubs(void** enter, void** leave, int** active)
GetStubs PROC
    lea     rax, EnterStub
    mov     [rcx], rax
    lea     rax, LeaveStub
    mov     [rdx], rax
    lea     rax, Active
    mov     [r8], rax
    ret
GetStubs ENDP
END
