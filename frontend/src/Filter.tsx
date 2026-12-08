import { useEffect, useState, type SubmitEvent } from 'react'
import { getJson, type SearchFilter } from './api'

const regions = [
  ['DQZd_uYs_oKb', 'Blekinge'],
  ['oDpK_oZ2_WYt', 'Dalarna'],
  ['K8iD_VQv_2BA', 'Gotland'],
  ['zupA_8Nt_xcD', 'Gävleborg'],
  ['wjee_qH2_yb6', 'Halland'],
  ['65Ms_7r1_RTG', 'Jämtland'],
  ['MtbE_xWT_eMi', 'Jönköping'],
  ['9QUH_2bb_6Np', 'Kalmar'],
  ['tF3y_MF9_h5G', 'Kronoberg'],
  ['9hXe_F4g_eTG', 'Norrbotten'],
  ['CaRE_1nn_cSU', 'Skåne'],
  ['CifL_Rzy_Mku', 'Stockholm'],
  ['s93u_BEb_sx2', 'Södermanland'],
  ['zBon_eET_fFU', 'Uppsala'],
  ['EVVp_h6U_GSZ', 'Värmland'],
  ['g5Tt_CAV_zBd', 'Västerbotten'],
  ['NvUF_SP1_1zo', 'Västernorrland'],
  ['G6DV_fKE_Viz', 'Västmanland'],
  ['zdoY_6u5_Krt', 'Västra Götaland'],
  ['xTCk_nT5_Zjm', 'Örebro'],
  ['oLT3_Q9p_3nn', 'Östergötland'],
]

export default function Filter() {
  const [filter, setFilter] = useState<SearchFilter>()
  const [failed, setFailed] = useState(false)
  const [saving, setSaving] = useState(false)
  const [message, setMessage] = useState('')

  useEffect(() => {
    const controller = new AbortController()
    getJson<SearchFilter>('/api/filter', controller.signal)
      .then(setFilter)
      .catch(() => !controller.signal.aborted && setFailed(true))
    return () => controller.abort()
  }, [])

  function change(changes: Partial<SearchFilter>) {
    setFilter((current) => current && { ...current, ...changes })
    setMessage('')
  }

  async function save(event: SubmitEvent<HTMLFormElement>) {
    event.preventDefault()
    setSaving(true)
    setMessage('')
    try {
      const response = await fetch('/api/filter', {
        method: 'PUT',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify(filter),
      })
      setMessage(response.ok ? 'Sparat. Används i natt eller när du trycker på Sök och matcha.' : 'Filtret kunde inte sparas. Försök igen.')
    } catch {
      setMessage('Filtret kunde inte sparas. Försök igen.')
    }
    setSaving(false)
  }

  if (failed) return <p role="alert">Filtret kunde inte hämtas. Ladda om sidan.</p>
  if (!filter) return <p className="muted">Hämtar filtret …</p>

  const everywhere = filter.regions.length === 0

  return (
    <form onSubmit={save}>
      <fieldset disabled={saving}>
        <legend>Var vill du jobba?</legend>
        <label className="check">
          <input type="checkbox" checked={everywhere} onChange={() => change({ regions: [] })} />
          Hela Sverige
        </label>
        <div className="regions">
          {regions.map(([id, name]) => (
            <label className="check" key={id}>
              <input
                type="checkbox"
                checked={filter.regions.includes(id)}
                onChange={(event) =>
                  change({
                    regions: event.target.checked
                      ? [...filter.regions, id]
                      : filter.regions.filter((region) => region !== id),
                  })
                }
              />
              {name}
            </label>
          ))}
        </div>
        <label className="check">
          <input
            type="checkbox"
            checked={everywhere || filter.includeRemote}
            disabled={everywhere}
            onChange={(event) => change({ includeRemote: event.target.checked })}
          />
          Distansjobb från hela Sverige
        </label>
      </fieldset>
      <div className="actions">
        <button className="button" disabled={saving}>
          Spara filter
        </button>
        <span role="status">{message}</span>
      </div>
    </form>
  )
}
