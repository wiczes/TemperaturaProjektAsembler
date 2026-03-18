.data
    zero_vector dd 8 dup(0)
    max_value dd 8 dup(255)
    blue_mask dd 8 dup(000000FFh)
    green_mask dd 8 dup(0FF00FF00h)

.code
MyProc1 proc
    ; RCX - source pixels pointer
    ; RDX - destination pixels pointer
    ; R8  - temperature value
    ; R9  - pixel count
    
    push rbp                       
    mov rbp, rsp                    
    sub rsp, 32             

    vmovd xmm2, r8d               
    vpbroadcastd ymm2, xmm2       
    
    vmovdqu ymm3, ymmword ptr [max_value]       
    vmovdqu ymm4, ymmword ptr [zero_vector]    
    
    xor rax, rax             
    
process_loop:
    cmp rax, r9               
    jge done                  
    
    ; Load 8 pixels (32 bytes) at once
    vmovdqu ymm0, ymmword ptr [rcx + rax*4]     
    
    ; Process blue channel
    vpand ymm5, ymm0, [blue_mask]   
    vpsubd ymm5, ymm5, ymm2        
    vpmaxsd ymm5, ymm5, ymm4       
    vpminsd ymm5, ymm5, ymm3      
    
    ; Process red channel
    vpsrld ymm6, ymm0, 16       
    vpand ymm6, ymm6, [blue_mask]   
    vpaddd ymm6, ymm6, ymm2       
    vpmaxsd ymm6, ymm6, ymm4       
    vpminsd ymm6, ymm6, ymm3    
    vpslld ymm6, ymm6, 16        

    
    ; Combine channels
    vpand ymm0, ymm0, [green_mask] 
    vpor ymm0, ymm0, ymm5        
    vpor ymm0, ymm0, ymm6         
    
    ; Store result
    vmovdqu ymmword ptr [rdx + rax*4], ymm0    
    
    add rax, 8
    jmp process_loop
    
done:
    vzeroupper                   
    mov rsp, rbp
    pop rbp                       
    xor rax, rax                  
    ret
MyProc1 endp

end