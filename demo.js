const sheets=[...document.querySelectorAll('.folder')];
const choices=[...document.querySelectorAll('[data-after]')];
function sync(){
  for(const button of choices)button.setAttribute('aria-pressed',sheets.every(s=>s.getAttribute('aria-pressed')===button.dataset.after));
}
for(const button of choices)button.onclick=()=>{
  for(const item of sheets)item.setAttribute('aria-pressed',button.dataset.after);
  sync();
};
for(const item of sheets)item.onclick=()=>{item.setAttribute('aria-pressed',item.getAttribute('aria-pressed')!=='true');sync()};
const shot=document.querySelector('#shot'),text=document.querySelector('#text');
const views=document.querySelectorAll('[data-src]');
for(const item of views)item.onclick=()=>{
  if(item.getAttribute('aria-pressed')==='true') return;
  for(const t of views)t.setAttribute('aria-pressed',t===item);
  if(item.dataset.srcset)shot.srcset=item.dataset.srcset;else shot.removeAttribute('srcset');
  shot.src=item.dataset.src;
  if(item.dataset.width)shot.width=Number(item.dataset.width);
  if(item.dataset.height)shot.height=Number(item.dataset.height);
  shot.alt=item.dataset.alt;
  shot.parentElement.href=item.dataset.src;
  text.textContent=item.dataset.description;
};
